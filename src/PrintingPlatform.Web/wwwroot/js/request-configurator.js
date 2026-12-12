import { parseStl, StlWithoutSurfaceError, maxFileBytes } from "./stl-model.js";

const form = document.querySelector("[data-wizard]");
if (form) {
    const preview = document.querySelector("[data-stl-upload]");
    const progress = document.querySelector("[data-wizard-progress]");
    const steps = [...form.querySelectorAll("[data-wizard-step]")];
    const markers = [...progress.children];
    const file = form.elements.ModelFile;
    const color = form.elements.Color;
    const fileError = document.getElementById("file-client-error");
    let step = 0;
    let check = Promise.resolve();
    let revision = 0;
    let navigating = false;

    function send(event, detail) {
        preview?.dispatchEvent(new CustomEvent(event, { detail }));
    }

    function showStep(index, focus = true) {
        step = index;
        steps.forEach((section, position) => { section.hidden = position !== index; });
        markers.forEach((marker, position) => {
            if (position === index) marker.setAttribute("aria-current", "step");
            else marker.removeAttribute("aria-current");
            marker.classList.toggle("is-done", position < index);
        });
        if (focus) steps[index].querySelector("h2").focus();
    }

    function validate(section) {
        const invalid = [...section.querySelectorAll("input, select, textarea")].find(field => !field.validity.valid);
        if (!invalid) return true;
        showStep(steps.indexOf(section), false);
        invalid.reportValidity();
        return false;
    }

    function updateSummary() {
        for (const cell of form.querySelectorAll("[data-review]")) {
            const field = form.elements[cell.dataset.review];
            const value = field === file ? file.files[0]?.name
                : field instanceof HTMLSelectElement ? field.selectedOptions[0]?.text
                : field.value.trim();
            cell.textContent = value || "—";
        }
    }

    async function checkFile() {
        const current = ++revision;
        const selected = file.files[0];
        file.setCustomValidity("");
        file.removeAttribute("aria-invalid");
        fileError.textContent = "";
        if (!selected) {
            send("studio:upload", { message: "" });
            return;
        }

        let message = "";
        if (!/\.stl$/i.test(selected.name) || !selected.size || selected.size > maxFileBytes) {
            message = "Изберете STL файл с размер до 20 MB.";
        } else {
            send("studio:upload", { message: "Подготовка на 3D прегледа…" });
            try {
                const positions = parseStl(await selected.arrayBuffer());
                if (current === revision) send("studio:upload", { positions });
                return;
            } catch (error) {
                if (error instanceof StlWithoutSurfaceError) {
                    if (current === revision) send("studio:upload", { message: "Файлът няма видима повърхност за преглед." });
                    return;
                }
                message = "Файлът не съдържа валиден STL модел.";
            }
        }

        if (current === revision) {
            file.setCustomValidity(message);
            file.setAttribute("aria-invalid", "true");
            fileError.textContent = message;
            send("studio:upload", { message: "Изберете друг файл за преглед." });
        }
    }

    file.addEventListener("change", () => { check = checkFile(); });
    color.addEventListener("input", () => send("studio:color", color.value));
    send("studio:color", color.value);
    form.addEventListener("input", event => {
        const field = event.target;
        if (!field.name) return;
        field.classList.remove("input-validation-error");
        const message = [...form.querySelectorAll("[data-valmsg-for]")]
            .find(item => item.dataset.valmsgFor === field.name);
        if (message) message.textContent = "";
    });
    form.addEventListener("click", event => {
        if (event.target.closest("[data-back]") && !navigating) showStep(step - 1);
        if (event.target.closest("[data-next]")) advance();
    });

    async function waitForFile() {
        // File selection can change while the previous file is still being read.
        let pending;
        do {
            pending = check;
            await pending;
        } while (pending !== check);
    }

    async function advance() {
        if (navigating) return;
        navigating = true;
        await waitForFile();
        navigating = false;
        if (!validate(steps[step])) return;
        if (step === steps.length - 2) updateSummary();
        showStep(step + 1);
    }

    form.addEventListener("submit", async event => {
        event.preventDefault();
        if (step < steps.length - 1) {
            await advance();
        } else if (!navigating) {
            navigating = true;
            await waitForFile();
            navigating = false;
            if (steps.every(validate)) HTMLFormElement.prototype.submit.call(form);
        }
    });

    form.noValidate = true;
    form.dataset.ready = "";
    progress.hidden = false;
    form.querySelectorAll("[data-wizard-only]").forEach(control => { control.hidden = false; });
    showStep(0, false);
    if (file.files.length) check = checkFile();
}
