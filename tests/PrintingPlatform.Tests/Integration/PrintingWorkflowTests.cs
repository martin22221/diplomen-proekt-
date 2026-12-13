using System.Buffers.Binary;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using Xunit;

namespace PrintingPlatform.Tests.Integration;

public sealed class PrintingWorkflowTests(WorkflowApplication app) : IClassFixture<WorkflowApplication>
{
    private static readonly byte[] Triangle = Encoding.UTF8.GetBytes("""
        solid triangle
          facet normal 0 0 1
            outer loop
              vertex 0 0 0
              vertex 1 0 0
              vertex 0 1 0
            endloop
          endfacet
        endsolid triangle
        """);

    [Fact]
    public async Task HomeLoadsARealDemoModelAndRoleAppropriateActions()
    {
        using var guest = app.NewClient();
        using var customer = await app.LoginAsync(RoleNames.Customer);
        using var staff = await app.LoginAsync(RoleNames.Operator);
        using var admin = await app.LoginAsync(RoleNames.Administrator);
        foreach (var (client, target) in new[]
        {
            (guest, "/Identity/Account/Login?returnUrl="),
            (customer, "/Requests/Create"),
            (staff, "/Operator/Workflow"),
            (admin, "/Admin")
        })
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
            Assert.Contains($"href=\"{target}", html);
            Assert.Contains("data-stl-source=\"/models/studio-flange.stl\"", html);
            Assert.Contains("Проследи изработката", html);
        }

        using var sample = await guest.GetAsync("/models/studio-flange.stl");
        Assert.Equal(HttpStatusCode.OK, sample.StatusCode);
        Assert.Equal("model/stl", sample.Content.Headers.ContentType?.MediaType);
        var bytes = await sample.Content.ReadAsByteArrayAsync();
        uint facets = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(80, 4));
        Assert.True(facets > 100);
        Assert.Equal(84L + 50L * facets, bytes.LongLength);
    }

    [Fact]
    public async Task FilteredBoardSeparatesQuotedRequestsAndConfirmedOrdersAndArchivesCancellation()
    {
        var (owner, _) = await app.RegisterAsync();
        using var customer = owner;
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var request = await CreateRequestAsync(customer);
        var filter = $"/Operator/Workflow?search={Uri.EscapeDataString(request.Title)}&material={request.MaterialId}";
        var requestTarget = $"/Operator/Workflow/RequestDetails/{request.Id}";
        string board = WebUtility.HtmlDecode(await staff.GetStringAsync(filter));
        Assert.Contains("Заявки (1) · Поръчки (0)", board);
        Assert.Contains(requestTarget, board);
        Assert.Contains("data-status=\"Submitted\"", board);

        var quote = await SendQuoteAsync(staff, request.Id);
        board = WebUtility.HtmlDecode(await staff.GetStringAsync(filter));
        Assert.Contains("data-status=\"Quoted\"", board);
        string acceptToken = await WorkflowApplication.GetTokenAsync(customer, $"/Quotes/Details/{quote.Id}");
        using var accepted = await WorkflowApplication.PostAsync(customer, $"/Quotes/Accept/{quote.Id}", acceptToken);
        Assert.Equal(HttpStatusCode.Redirect, accepted.StatusCode);

        var order = await ReadOrderAsync(quote.Id);
        string operatorOrder = $"/Operator/Workflow/OrderDetails/{order.Id}";
        board = WebUtility.HtmlDecode(await staff.GetStringAsync(filter));
        Assert.Contains("Заявки (1) · Поръчки (1)", board);
        Assert.Contains(operatorOrder, board);
        Assert.Contains("Потвърдени поръчки за започване", board);
        Assert.Contains("data-status=\"Confirmed\"", board);

        string changeToken = await WorkflowApplication.GetTokenAsync(staff, operatorOrder);
        using var cancelled = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/ChangeStatus/{order.Id}",
            changeToken, ("nextStatus", "Cancelled"));
        Assert.Equal(HttpStatusCode.Redirect, cancelled.StatusCode);

        string details = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Orders/Details/{order.Id}"));
        Assert.Contains("Поръчката е отменена.", details);
        Assert.DoesNotContain("aria-current=\"step\"", details);
        Assert.Equal(4, details.Split("<time ", StringSplitOptions.None).Length - 1);
        Assert.DoesNotContain("name=\"nextStatus\"", details);
        board = WebUtility.HtmlDecode(await staff.GetStringAsync(filter));
        Assert.Contains("data-status=\"Cancelled\"", board);
        Assert.Contains(operatorOrder, board);
        string noResults = WebUtility.HtmlDecode(await staff.GetStringAsync("/Operator/Workflow?search=no-record-expected"));
        Assert.Contains("Заявки (0) · Поръчки (0)", noResults);
        Assert.DoesNotContain(requestTarget, noResults);
    }

    [Fact]
    public async Task RegistrationAndLoginUseTheSiteLayout()
    {
        using var client = app.NewClient();
        foreach (string route in new[] { "/", "/Identity/Account/Register", "/Identity/Account/Login" })
        {
            string html = await client.GetStringAsync(route);
            Assert.Contains("<html lang=\"bg\">", html);
            Assert.Contains("href=\"/css/site.css\"", html);
            Assert.Contains("href=\"/Materials\"", html);
            Assert.DoesNotContain("PrintingPlatform.Web", html);
            if (route != "/")
            {
                Assert.Contains("class=\"auth-panel\"", html);
            }
        }
    }

    [Fact]
    public async Task RegisterSubmitQuoteAcceptAndTrackThroughMvc()
    {
        var (owner, email) = await app.RegisterAsync();
        using var customer = owner;
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var roles = await app.QueryAsync(db => (
            from user in db.Users
            join assignment in db.UserRoles on user.Id equals assignment.UserId
            join role in db.Roles on assignment.RoleId equals role.Id
            where user.Email == email
            select role.Name).ToListAsync());
        Assert.Equal(new[] { RoleNames.Customer }, roles);

        var request = await CreateRequestAsync(customer);
        Assert.Equal(RequestStatus.Submitted, request.Status);
        Assert.Equal(2, request.Quantity);
        var file = Assert.Single(request.Files);
        Assert.Equal("triangle.stl", file.OriginalName);
        string downloadPath = $"/ModelFiles/Download/{file.Id}";
        foreach (var (client, detailsUrl) in new[]
        {
            (customer, $"/Requests/Details/{request.Id}"),
            (staff, $"/Operator/Workflow/RequestDetails/{request.Id}")
        })
        {
            string requestDetails = await client.GetStringAsync(detailsUrl);
            Assert.Contains("data-stl-preview", requestDetails);
            Assert.Contains($"href=\"{downloadPath}\"", requestDetails);
            Assert.Contains("src=\"/js/stl-preview.js", requestDetails);
            using var download = await client.GetAsync(downloadPath);
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal("application/octet-stream", download.Content.Headers.ContentType?.MediaType);
            Assert.Equal(Triangle, await download.Content.ReadAsByteArrayAsync());
        }
        await AssertStatusAsync(customer, $"/uploads/{file.StorageKey}.stl", HttpStatusCode.NotFound);

        var quote = await SendQuoteAsync(staff, request.Id);
        Assert.Equal(32.50m, quote.TotalPrice);
        Assert.Equal(4, quote.ProductionDays);
        string acceptPath = $"/Quotes/Accept/{quote.Id}";
        string token = await WorkflowApplication.GetTokenAsync(customer, $"/Quotes/Details/{quote.Id}");
        string offer = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Quotes/Details/{quote.Id}"));
        Assert.Contains("data-status=\"Valid\"", offer);
        Assert.Contains($"data-stl-source=\"{downloadPath}\"", offer);
        Assert.Contains("Приеми офертата", offer);
        using var first = await WorkflowApplication.PostAsync(customer, acceptPath, token);
        using var second = await WorkflowApplication.PostAsync(customer, acceptPath, token);
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(first.StatusCode, second.StatusCode);
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        string acceptedOffer = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Quotes/Details/{quote.Id}"));
        Assert.Contains("data-status=\"Accepted\"", acceptedOffer);
        Assert.DoesNotContain("Приеми офертата", acceptedOffer);

        var order = await ReadOrderAsync(quote.Id);
        Assert.Equal(RequestStatus.Converted, order.Quote.PrintRequest.Status);
        Assert.Equal(32.50m, order.AgreedTotal);
        var initial = Assert.Single(order.History);
        Assert.Equal(OrderStatus.Confirmed, initial.Status);
        Assert.Equal(request.CustomerId, initial.ChangedById);

        string statusPath = $"/Operator/Workflow/ChangeStatus/{order.Id}";
        string detailsPath = $"/Operator/Workflow/OrderDetails/{order.Id}";
        string statusToken = await WorkflowApplication.GetTokenAsync(staff, detailsPath);
        using var invalid = await WorkflowApplication.PostAsync(staff, statusPath, statusToken, ("nextStatus", "Ready"));
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        foreach (var status in new[] { OrderStatus.InProduction, OrderStatus.Ready, OrderStatus.Completed })
        {
            using var response = await WorkflowApplication.PostAsync(staff, statusPath, statusToken,
                ("nextStatus", status.ToString()));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        string details = await customer.GetStringAsync($"/Orders/Details/{order.Id}");
        order = await ReadOrderAsync(quote.Id);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Equal(new[] { OrderStatus.Confirmed, OrderStatus.InProduction, OrderStatus.Ready, OrderStatus.Completed },
            order.History.OrderBy(entry => entry.Id).Select(entry => entry.Status));
        Assert.Contains("История на статусите", details);
        Assert.Contains("InProduction", details);
        Assert.Contains("data-stage=\"Completed\" aria-current=\"step\"", details);
        Assert.DoesNotContain("name=\"nextStatus\"", details);
    }

    [Fact]
    public async Task CustomerRequestListShowsEmptyStateAndOwnRequestWithCatalogNames()
    {
        var (client, _) = await app.RegisterAsync();
        using var customer = client;
        const string route = "/Requests";
        string empty = WebUtility.HtmlDecode(await customer.GetStringAsync(route));
        Assert.Contains("Все още нямате заявки", empty);
        Assert.Contains("href=\"/Requests/Create\"", empty);

        var request = await CreateRequestAsync(customer);
        var catalog = await app.QueryAsync(db => db.PrintRequests.Where(item => item.Id == request.Id)
            .Select(item => new { Material = item.Material.Name, Service = item.PrintService.Name }).SingleAsync());

        string list = WebUtility.HtmlDecode(await customer.GetStringAsync(route));
        Assert.Contains($"Заявка № {request.Id}", list);
        Assert.Contains(request.Title, list);
        Assert.Contains($"<dd>{catalog.Material}</dd>", list);
        Assert.Contains($"<dd>{catalog.Service}</dd>", list);
        Assert.Contains($"<dd>{request.Quantity}</dd>", list);
        Assert.Contains($"data-stl-thumbnail=\"/ModelFiles/Download/{Assert.Single(request.Files).Id}\" data-stl-color=\"Blue\"", list);
        Assert.Contains(">Подадена</span>", list);
        Assert.Contains($"href=\"/Requests/Details/{request.Id}\"", list);
        Assert.DoesNotContain("Все още нямате заявки", list);

        using var staff = await app.LoginAsync(RoleNames.Operator);
        await SendQuoteAsync(staff, request.Id);
        Assert.Contains(">Изпратена оферта</span>", WebUtility.HtmlDecode(await customer.GetStringAsync(route)));
    }

    [Fact]
    public async Task RejectsAnonymousRequestsWrongRolesForeignRecordsAndMissingAntiforgery()
    {
        using var anonymous = app.NewClient();
        using var customer = await app.LoginAsync(RoleNames.Customer);
        using var staff = await app.LoginAsync(RoleNames.Operator);
        using var admin = await app.LoginAsync(RoleNames.Administrator);
        var (owner, _) = await app.RegisterAsync();
        using var recordOwner = owner;
        var request = await CreateRequestAsync(recordOwner);
        var quote = await SendQuoteAsync(staff, request.Id);

        string downloadPath = $"/ModelFiles/Download/{Assert.Single(request.Files).Id}";
        await AssertRedirectAsync(anonymous, "/Requests/Create", "/Identity/Account/Login");
        await AssertRedirectAsync(anonymous, downloadPath, "/Identity/Account/Login");
        await AssertRedirectAsync(customer, "/Operator/Workflow", "/Home/AccessDenied");
        await AssertRedirectAsync(staff, "/Requests/Create", "/Home/AccessDenied");
        await AssertRedirectAsync(staff, "/Admin/Catalog?kind=Material", "/Home/AccessDenied");
        await AssertRedirectAsync(admin, downloadPath, "/Home/AccessDenied");
        await AssertStatusAsync(customer, $"/Requests/Details/{request.Id}", HttpStatusCode.NotFound);
        await AssertStatusAsync(customer, $"/Quotes/Details/{quote.Id}", HttpStatusCode.NotFound);
        await AssertStatusAsync(customer, downloadPath, HttpStatusCode.NotFound);
        Assert.DoesNotContain(request.Title, await customer.GetStringAsync("/Requests"));

        var customerToken = await WorkflowApplication.GetTokenAsync(customer, "/Requests/Create");
        using var foreign = await WorkflowApplication.PostAsync(customer, $"/Quotes/Accept/{quote.Id}", customerToken);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var wrongRole = await WorkflowApplication.PostAsync(customer, $"/Operator/Workflow/Quote/{request.Id}", customerToken);
        Assert.Equal(HttpStatusCode.Redirect, wrongRole.StatusCode);
        AssertRedirectPath(wrongRole, "/Home/AccessDenied");
        using var missingToken = await recordOwner.PostAsync($"/Quotes/Accept/{quote.Id}", new StringContent(""));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        Assert.False(await app.QueryAsync(db => db.Orders.AnyAsync(item => item.QuoteId == quote.Id)));

        string ownerToken = await WorkflowApplication.GetTokenAsync(recordOwner, $"/Quotes/Details/{quote.Id}");
        using var accepted = await WorkflowApplication.PostAsync(recordOwner, $"/Quotes/Accept/{quote.Id}", ownerToken);
        Assert.Equal(HttpStatusCode.Redirect, accepted.StatusCode);
        var order = await ReadOrderAsync(quote.Id);
        await AssertStatusAsync(customer, $"/Orders/Details/{order.Id}", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ExpiredOfferCannotCreateAnOrder()
    {
        using var customer = await app.LoginAsync(RoleNames.Customer);
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var request = await CreateRequestAsync(customer);
        var quote = await SendQuoteAsync(staff, request.Id);
        await app.QueryAsync(async db =>
        {
            var tracked = await db.Quotes.SingleAsync(item => item.Id == quote.Id);
            tracked.ValidUntil = DateTimeOffset.UtcNow.AddMinutes(-10);
            return await db.SaveChangesAsync();
        });

        string offer = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Quotes/Details/{quote.Id}"));
        Assert.Contains("data-status=\"Expired\"", offer);
        Assert.DoesNotContain("Приеми офертата", offer);
        string token = await WorkflowApplication.GetTokenAsync(customer, "/Requests/Create");
        using var response = await WorkflowApplication.PostAsync(customer, $"/Quotes/Accept/{quote.Id}", token);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False(await app.QueryAsync(db => db.Orders.AnyAsync(item => item.QuoteId == quote.Id)));
        Assert.Equal(RequestStatus.Quoted, await app.QueryAsync(db => db.PrintRequests
            .Where(item => item.Id == request.Id).Select(item => item.Status).SingleAsync()));
    }

    [Fact]
    public async Task DevelopmentDemoAccountCannotSignInInProduction()
    {
        using var production = app.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        using var response = await app.AttemptDemoLoginAsync(client, RoleNames.Administrator);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AssertRedirectAsync(client, "/Admin/Catalog?kind=Material", "/Identity/Account/Login");
    }

    [Fact]
    public async Task SimultaneousAcceptanceReturnsTheSameOrderForSqlServer()
    {
        using var firstCustomer = await app.LoginAsync(RoleNames.Customer);
        using var secondCustomer = await app.LoginAsync(RoleNames.Customer);
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var request = await CreateRequestAsync(firstCustomer);
        var quote = await SendQuoteAsync(staff, request.Id);
        string firstToken = await WorkflowApplication.GetTokenAsync(firstCustomer, $"/Quotes/Details/{quote.Id}");
        string secondToken = await WorkflowApplication.GetTokenAsync(secondCustomer, $"/Quotes/Details/{quote.Id}");
        string target = $"/Quotes/Accept/{quote.Id}";

        if (app.UsesSqlServer)
        {
            app.SynchronizeNextTwoOrderWrites();
        }

        var firstCall = WorkflowApplication.PostAsync(firstCustomer, target, firstToken);
        if (!app.UsesSqlServer)
        {
            await firstCall;
        }

        var secondCall = WorkflowApplication.PostAsync(secondCustomer, target, secondToken);
        await Task.WhenAll(firstCall, secondCall);
        using var first = await firstCall;
        using var second = await secondCall;
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(first.StatusCode, second.StatusCode);
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Single((await ReadOrderAsync(quote.Id)).History);
    }

    [Theory]
    [InlineData("triangle.obj", "extension")]
    [InlineData("triangle.stl", "empty")]
    [InlineData("triangle.stl", "text")]
    [InlineData("triangle.stl", "badBinary")]
    [InlineData("triangle.stl", "oversized")]
    public async Task InvalidUploadsAreRejectedBeforeRequestIsSaved(string fileName, string sample)
    {
        using var customer = await app.LoginAsync(RoleNames.Customer);
        var (materialId, serviceId) = await ActiveCatalogAsync();
        string title = $"invalid-{Guid.NewGuid():N}";
        byte[] bytes = sample switch
        {
            "extension" => Triangle,
            "empty" => [],
            "badBinary" => BinaryTriangle(float.NaN),
            "oversized" => new byte[ModelFileStorage.MaxFileBytes + 1],
            _ => Encoding.UTF8.GetBytes("not a model")
        };
        using var response = await SubmitAsync(customer, title, materialId, serviceId, fileName, bytes);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("validation-summary-errors", html);
        Assert.Contains("id=\"file-error\"", html);
        Assert.Contains("Качете валиден ASCII или binary STL файл", html);
        Assert.Contains($"value=\"{title}\"", html);
        Assert.False(await app.QueryAsync(db => db.PrintRequests.AnyAsync(item => item.Title == title)));
    }

    [Fact]
    public async Task AdminCanEditAndDeactivateReferencedMaterialAndService()
    {
        using var admin = await app.LoginAsync(RoleNames.Administrator);
        using var customer = await app.LoginAsync(RoleNames.Customer);
        var materialName = $"Nylon-{Guid.NewGuid():N}";
        var serviceName = $"Защитен каталог {Guid.NewGuid():N}";
        await SaveCatalogAsync(admin, "Material", null, materialName, true);
        await SaveCatalogAsync(admin, "Service", null, serviceName, true);
        int materialId = await app.QueryAsync(db => db.Materials.Where(item => item.Name == materialName)
            .Select(item => item.Id).SingleAsync());
        int serviceId = await app.QueryAsync(db => db.PrintServices.Where(item => item.Name == serviceName)
            .Select(item => item.Id).SingleAsync());
        Assert.Contains(materialName, WebUtility.HtmlDecode(await customer.GetStringAsync("/Materials")));
        Assert.Contains(serviceName, WebUtility.HtmlDecode(await customer.GetStringAsync("/Services")));
        string title = $"reference-{Guid.NewGuid():N}";
        using var created = await SubmitAsync(customer, title, materialId, serviceId, "binary.stl", BinaryTriangle(1));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);

        await SaveCatalogAsync(admin, "Material", materialId, materialName, false);
        await SaveCatalogAsync(admin, "Service", serviceId, serviceName, false);
        Assert.DoesNotContain(materialName, WebUtility.HtmlDecode(await customer.GetStringAsync("/Materials")));
        Assert.DoesNotContain(serviceName, WebUtility.HtmlDecode(await customer.GetStringAsync("/Services")));
        Assert.Contains(materialName, await customer.GetStringAsync(created.Headers.Location));
        Assert.True(await app.QueryAsync(db => db.PrintRequests.AnyAsync(item =>
            item.Title == title && item.MaterialId == materialId && item.PrintServiceId == serviceId)));
        using var disabled = await SubmitAsync(customer, title + "-disabled", materialId, serviceId, "triangle.stl", Triangle);
        Assert.Equal(HttpStatusCode.OK, disabled.StatusCode);
        Assert.False(await app.QueryAsync(db => db.PrintRequests.AnyAsync(item => item.Title == title + "-disabled")));
    }

    [Fact]
    public async Task AdminEditWithoutCatalogKindDoesNotModifyMaterial()
    {
        using var admin = await app.LoginAsync(RoleNames.Administrator);
        string materialName = $"Material-{Guid.NewGuid():N}";
        await SaveCatalogAsync(admin, "Material", null, materialName, true);
        int materialId = await app.QueryAsync(db => db.Materials.Where(item => item.Name == materialName)
            .Select(item => item.Id).SingleAsync());

        string route = $"/Admin/Catalog/Edit/{materialId}";
        string token = await WorkflowApplication.GetTokenAsync(admin, route + "?kind=Material");
        using var response = await WorkflowApplication.PostAsync(admin, route, token,
            ("Name", materialName + "-changed"), ("IsActive", "true"));

        Assert.Equal(materialName, await app.QueryAsync(db => db.Materials.Where(item => item.Id == materialId)
            .Select(item => item.Name).SingleAsync()));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertStatusAsync(admin, route, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task OperatorCanReviewAndRejectAndCustomerCanCancelBeforeAcceptance()
    {
        var (owner, _) = await app.RegisterAsync();
        using var customer = owner;
        using var staff = await app.LoginAsync(RoleNames.Operator);

        var rejected = await CreateRequestAsync(customer);
        string operatorPath = $"/Operator/Workflow/RequestDetails/{rejected.Id}";
        string token = await WorkflowApplication.GetTokenAsync(staff, operatorPath);
        Assert.Contains("Започни преглед", await staff.GetStringAsync(operatorPath));
        using (var review = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/StartReview/{rejected.Id}", token))
        {
            Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
        }

        Assert.Equal(RequestStatus.UnderReview, await RequestStatusAsync(rejected.Id));
        using (var reject = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/Reject/{rejected.Id}", token))
        {
            Assert.Equal(HttpStatusCode.Redirect, reject.StatusCode);
        }

        Assert.Equal(RequestStatus.Rejected, await RequestStatusAsync(rejected.Id));
        string customerDetails = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Requests/Details/{rejected.Id}"));
        Assert.Contains(">Отхвърлена</span>", customerDetails);
        Assert.DoesNotContain("Отмени заявката", customerDetails);
        string customerToken = await WorkflowApplication.GetTokenAsync(customer, "/Requests/Create");
        using (var late = await WorkflowApplication.PostAsync(customer, $"/Requests/Cancel/{rejected.Id}", customerToken))
        {
            Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
            Assert.Contains("class=\"panel empty-state status-page\"", await late.Content.ReadAsStringAsync());
        }

        var cancelled = await CreateRequestAsync(customer);
        var quote = await SendQuoteAsync(staff, cancelled.Id);
        string detailsPath = $"/Requests/Details/{cancelled.Id}";
        Assert.Contains("Отмени заявката", await customer.GetStringAsync(detailsPath));
        using (var cancel = await WorkflowApplication.PostAsync(customer, $"/Requests/Cancel/{cancelled.Id}",
                   await WorkflowApplication.GetTokenAsync(customer, detailsPath)))
        {
            Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);
        }

        string afterCancel = WebUtility.HtmlDecode(await customer.GetStringAsync(detailsPath));
        Assert.Contains("Заявката е отменена.", afterCancel);
        Assert.Contains(">Отменена</span>", afterCancel);
        Assert.DoesNotContain("Отмени заявката", afterCancel);

        Assert.Equal(RequestStatus.Cancelled, await RequestStatusAsync(cancelled.Id));
        using var accept = await WorkflowApplication.PostAsync(customer, $"/Quotes/Accept/{quote.Id}", customerToken);
        Assert.Equal(HttpStatusCode.Conflict, accept.StatusCode);
        Assert.False(await app.QueryAsync(db => db.Orders.AnyAsync(item => item.QuoteId == quote.Id)));

        using var stranger = await app.LoginAsync(RoleNames.Customer);
        using var foreign = await WorkflowApplication.PostAsync(stranger, $"/Requests/Cancel/{cancelled.Id}",
            await WorkflowApplication.GetTokenAsync(stranger, "/Requests/Create"));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    [Fact]
    public async Task OperatorSeesSentOfferAndHistoryShowsWhoChangedTheStatus()
    {
        var (owner, _) = await app.RegisterAsync();
        using var customer = owner;
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var request = await CreateRequestAsync(customer);
        Assert.Contains("data-stl-color=\"Blue\"", await customer.GetStringAsync($"/Requests/Details/{request.Id}"));

        var quote = await SendQuoteAsync(staff, request.Id);
        string operatorPath = $"/Operator/Workflow/RequestDetails/{request.Id}";
        string operatorView = WebUtility.HtmlDecode(await staff.GetStringAsync(operatorPath));
        Assert.Contains($"Изпратена оферта № {quote.Id}", operatorView);
        Assert.DoesNotContain("Отхвърли заявката", operatorView);

        string acceptToken = await WorkflowApplication.GetTokenAsync(customer, $"/Quotes/Details/{quote.Id}");
        using (var accepted = await WorkflowApplication.PostAsync(customer, $"/Quotes/Accept/{quote.Id}", acceptToken))
        {
            Assert.Equal(HttpStatusCode.Redirect, accepted.StatusCode);
        }

        var order = await ReadOrderAsync(quote.Id);
        Assert.Contains($"/Operator/Workflow/OrderDetails/{order.Id}", await staff.GetStringAsync(operatorPath));
        string orderPath = $"/Operator/Workflow/OrderDetails/{order.Id}";
        string statusToken = await WorkflowApplication.GetTokenAsync(staff, orderPath);
        using (var started = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/ChangeStatus/{order.Id}",
                   statusToken, ("nextStatus", "InProduction")))
        {
            Assert.Equal(HttpStatusCode.Redirect, started.StatusCode);
        }

        using var invalid = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/ChangeStatus/{order.Id}",
            statusToken, ("nextStatus", "Completed"));
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        Assert.Contains("Преходът между тези статуси не е разрешен.",
            WebUtility.HtmlDecode(await invalid.Content.ReadAsStringAsync()));

        string customerOrder = WebUtility.HtmlDecode(await customer.GetStringAsync($"/Orders/Details/{order.Id}"));
        Assert.Contains("от Вас", customerOrder);
        Assert.Contains("от оператор", customerOrder);
        Assert.DoesNotContain(DemoAccounts.Email(RoleNames.Operator), customerOrder);
        Assert.Contains(DemoAccounts.Email(RoleNames.Operator), await staff.GetStringAsync(orderPath));
    }

    [Fact]
    public async Task DuplicateQuoteIsReportedAsConflictOnEveryDatabase()
    {
        using var customer = await app.LoginAsync(RoleNames.Customer);
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var request = await CreateRequestAsync(customer);
        await SendQuoteAsync(staff, request.Id);

        bool saved = await app.QueryAsync(async db =>
        {
            var repository = new PrintingPlatform.Web.Data.PrintingRepository(db);
            repository.Add(new Quote
            {
                PrintRequestId = request.Id,
                TotalPrice = 10,
                ProductionDays = 1,
                ValidUntil = DateTimeOffset.UtcNow.AddDays(1)
            });
            return await repository.TrySaveWorkflowAsync();
        });

        Assert.False(saved);
        Assert.Equal(1, await app.QueryAsync(db => db.Quotes.CountAsync(item => item.PrintRequestId == request.Id)));
    }

    [Fact]
    public async Task OperatorArchiveIsPagedWithStableOrderAndKeepsFilters()
    {
        var (owner, email) = await app.RegisterAsync();
        owner.Dispose();
        using var staff = await app.LoginAsync(RoleNames.Operator);
        var (materialId, serviceId) = await ActiveCatalogAsync();
        string prefix = $"archive-{Guid.NewGuid():N}";
        var createdAt = DateTimeOffset.UtcNow;

        // 13 архивирани заявки с еднаква дата: подредбата трябва да се реши по номера.
        var ids = await app.QueryAsync(async db =>
        {
            string customerId = await db.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync();
            var requests = Enumerable.Range(1, 13).Select(index => new PrintRequest
            {
                CustomerId = customerId,
                MaterialId = materialId,
                PrintServiceId = serviceId,
                Title = $"{prefix}-{index:00}",
                Color = "Blue",
                Status = RequestStatus.Cancelled,
                CreatedAt = createdAt
            }).ToList();
            db.PrintRequests.AddRange(requests);
            await db.SaveChangesAsync();
            return requests.Select(request => request.Id).OrderByDescending(id => id).ToList();
        });

        string filter = $"/Operator/Workflow?search={prefix}&material={materialId}";
        string first = WebUtility.HtmlDecode(await staff.GetStringAsync(filter));
        Assert.Contains("Заявки (13) · Поръчки (0)", first);
        Assert.Contains("Страница 1 от 2", first);
        Assert.Equal(ids.Take(12), RequestLinks(first));
        Assert.Contains($"href=\"/Operator/Workflow?search={prefix}&material={materialId}&page=2#workflow-archive\"", first);

        string second = WebUtility.HtmlDecode(await staff.GetStringAsync(filter + "&page=2"));
        Assert.Contains("Заявки (13) · Поръчки (0)", second);
        Assert.Contains("Страница 2 от 2", second);
        Assert.Equal(ids.Skip(12), RequestLinks(second));
        Assert.Contains($"href=\"/Operator/Workflow?search={prefix}&material={materialId}&page=1#workflow-archive\"", second);

        // Несъществуваща страница показва последната, а не празен архив.
        Assert.Equal(ids.Skip(12), RequestLinks(WebUtility.HtmlDecode(await staff.GetStringAsync(filter + "&page=99"))));
    }

    private static List<int> RequestLinks(string html) =>
        System.Text.RegularExpressions.Regex.Matches(html, "href=\"/Operator/Workflow/RequestDetails/(\\d+)\"")
            .Select(match => int.Parse(match.Groups[1].Value)).ToList();

    private Task<RequestStatus> RequestStatusAsync(int requestId) => app.QueryAsync(db => db.PrintRequests
        .Where(item => item.Id == requestId).Select(item => item.Status).SingleAsync());

    private async Task<PrintRequest> CreateRequestAsync(HttpClient client)
    {
        var (materialId, serviceId) = await ActiveCatalogAsync();
        string title = $"test-{Guid.NewGuid():N}";
        using var response = await SubmitAsync(client, title, materialId, serviceId, "triangle.stl", Triangle);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return await app.QueryAsync(db => db.PrintRequests.Include(item => item.Files).SingleAsync(item => item.Title == title));
    }

    private async Task<(int MaterialId, int ServiceId)> ActiveCatalogAsync()
    {
        return await app.QueryAsync(async db =>
        {
            int material = await db.Materials.Where(item => item.IsActive).Select(item => item.Id).FirstAsync();
            int service = await db.PrintServices.Where(item => item.IsActive).Select(item => item.Id).FirstAsync();
            return (material, service);
        });
    }

    private async Task<Quote> SendQuoteAsync(HttpClient staff, int requestId)
    {
        string token = await WorkflowApplication.GetTokenAsync(staff, $"/Operator/Workflow/RequestDetails/{requestId}");
        using var response = await WorkflowApplication.PostAsync(staff, $"/Operator/Workflow/Quote/{requestId}", token,
            ("Offer.TotalPrice", "32,50"), ("Offer.ProductionDays", "4"), ("Offer.ValidForDays", "7"));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return await app.QueryAsync(db => db.Quotes.SingleAsync(item => item.PrintRequestId == requestId));
    }

    private Task<Order> ReadOrderAsync(int quoteId) => app.QueryAsync(db => db.Orders
        .Include(item => item.Quote).ThenInclude(quote => quote.PrintRequest).Include(item => item.History)
        .SingleAsync(item => item.QuoteId == quoteId));

    private static async Task<HttpResponseMessage> SubmitAsync(HttpClient client, string title,
        int materialId, int serviceId, string fileName, byte[] bytes)
    {
        const string route = "/Requests/Create";
        string token = await WorkflowApplication.GetTokenAsync(client, route);
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in new[]
        {
            ("__RequestVerificationToken", token), ("Title", title), ("MaterialId", materialId.ToString()),
            ("ServiceId", serviceId.ToString()), ("Quantity", "2"), ("Color", "Blue")
        })
        {
            form.Add(new StringContent(value), name);
        }

        form.Add(new ByteArrayContent(bytes), "ModelFile", fileName);
        return await client.PostAsync(route, form);
    }

    private static async Task SaveCatalogAsync(HttpClient client, string kind, int? id, string name, bool active)
    {
        string route = id.HasValue ? $"/Admin/Catalog/Edit/{id}?kind={kind}" : $"/Admin/Catalog/Edit?kind={kind}";
        string token = await WorkflowApplication.GetTokenAsync(client, route);
        using var response = await WorkflowApplication.PostAsync(client, route, token,
            ("Name", name), ("Description", "Проверка на каталога"), ("IsActive", active ? "true" : "false"));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static byte[] BinaryTriangle(float normal)
    {
        var bytes = new byte[134];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), 1);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(92), normal);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(108), 1);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(124), 1);
        return bytes;
    }

    private static async Task AssertStatusAsync(HttpClient client, string route, HttpStatusCode expected)
    {
        using var response = await client.GetAsync(route);
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task AssertRedirectAsync(HttpClient client, string route, string location)
    {
        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        AssertRedirectPath(response, location);
    }

    private static void AssertRedirectPath(HttpResponseMessage response, string path)
    {
        var location = response.Headers.Location;
        Assert.NotNull(location);
        Assert.Equal(path, location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString.Split('?')[0]);
    }
}
