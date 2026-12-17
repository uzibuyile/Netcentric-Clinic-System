(function () {
    "use strict";
    function controls(form) { return Array.from(form.querySelectorAll("input,select,textarea")).filter(function (input) { return !/^(hidden|submit|button|reset|image)$/.test(input.type); }); }
    function visible(input) {
        var closed = input.closest("details:not([open])");
        return !input.disabled && !input.readOnly && (input.getClientRects().length > 0 || !!closed && closed.getClientRects().length > 0);
    }
    function group(input) { return input.getAttribute("data-validation-group") || "default"; }
    function labelFor(input) { return input.labels && input.labels.length ? input.labels[0] : null; }
    function nameFor(input) { var label = labelFor(input); return label ? label.textContent.replace(/\*/g, "").trim().replace(/\s*\(optional\)/i, "") : "this field"; }
    function errorFor(input) {
        var id = input.id + "_field_error", error = document.getElementById(id);
        if (!error) {
            error = document.createElement("span"); error.id = id; error.className = "field-error";
            error.setAttribute("aria-live", "polite"); error.hidden = true;
            var anchor = input.closest(".password-control") || input;
            if (input.type === "checkbox" && input.parentElement.tagName === "SPAN") anchor = input.parentElement;
            anchor.insertAdjacentElement("afterend", error);
        }
        var described = (input.getAttribute("aria-describedby") || "").split(/\s+/).filter(Boolean);
        if (described.indexOf(id) < 0) { described.push(id); input.setAttribute("aria-describedby", described.join(" ")); }
        return error;
    }
    function markers(input) {
        var label = labelFor(input);
        if (label) label.classList.toggle("field-label-required", input.required);
        if (input.required) input.setAttribute("aria-required", "true"); else input.removeAttribute("aria-required");
    }
    function describe(input) {
        var v = input.validity;
        if (v.valueMissing) {
            if (input.id.endsWith("_PrivacyAck")) return "Acknowledge the privacy policy and terms before continuing.";
            if (input.id.endsWith("_ConfirmPassword")) return "Enter your new password again to confirm it.";
            if (input.id.endsWith("_Code")) return "Enter the six-digit verification code.";
            if (input.id.endsWith("_IdNumber")) return "Enter your 13-digit South African ID number.";
            return input.getAttribute("data-required-message") || (input.type === "checkbox" ? "Please confirm this before continuing." : "Enter your " + nameFor(input).toLowerCase() + ".");
        }
        if (v.customError) return input.validationMessage;
        if (v.typeMismatch && input.type === "email") return "Enter a valid email address, for example name@example.com.";
        if (v.patternMismatch) return input.getAttribute("data-exact-digits") ? "Enter exactly " + input.getAttribute("data-exact-digits") + " digits." : "Check the format of " + nameFor(input).toLowerCase() + ".";
        if (v.tooShort) return "Enter at least " + input.minLength + " characters.";
        if (v.tooLong) return "Use no more than " + input.maxLength + " characters.";
        if (v.rangeUnderflow) return "Choose " + input.min + " or later.";
        if (v.rangeOverflow) return "Choose " + input.max + " or earlier.";
        if (v.badInput) return "Enter a valid " + nameFor(input).toLowerCase() + ".";
        return v.valid ? "" : "Check " + nameFor(input).toLowerCase() + ".";
    }
    function render(input) {
        var error = errorFor(input), message = error.getAttribute("data-server-field-error") ? error.textContent : describe(input);
        var invalid = !!message || !input.validity.valid;
        // The established live checklist already explains password-strength failures.
        if (input.id.endsWith("_NewPassword") && input.value && input.getAttribute("data-password-policy-valid") === "false") {
            var widget = document.querySelector('[data-password-requirements="' + input.id + '"]');
            if (widget) { widget.classList.add("is-visible"); widget.setAttribute("aria-hidden", "false"); message = ""; }
        }
        error.textContent = message; error.hidden = !message;
        input.classList.toggle("field-invalid", invalid); input.setAttribute("aria-invalid", String(invalid));
        return !invalid;
    }
    function relevant(form, submitter) {
        var selected = submitter ? group(submitter) : "default";
        return controls(form).filter(function (input) { return visible(input) && group(input) === selected; });
    }
    function bypass(submitter) { return !!submitter && (submitter.formNoValidate || submitter.hasAttribute("data-skip-validation")); }
    function isValid(form, submitter) { return bypass(submitter) || relevant(form, submitter).every(function (input) { return input.validity.valid && !errorFor(input).hasAttribute("data-server-field-error"); }); }
    function summary(form, invalid, announce) {
        var box = form.querySelector("[data-inline-validation-summary]");
        if (!box) {
            box = document.createElement("div"); box.className = "inline-validation-summary"; box.setAttribute("data-inline-validation-summary", "true");
            box.tabIndex = -1;
            var area = form.querySelector(".registration-card,.login-card,.contact-form-card,.portal-section") || form;
            var header = area.querySelector("header");
            if (header) header.insertAdjacentElement("afterend", box); else area.insertBefore(box, area.firstChild);
        }
        box.setAttribute("role", announce ? "alert" : "region"); box.setAttribute("aria-label", "Form errors");
        box.replaceChildren(); box.hidden = !invalid.length;
        if (invalid.length) {
            var lead = document.createElement("p"); lead.textContent = "Please check the following fields:"; box.appendChild(lead);
            var list = document.createElement("ul");
            invalid.forEach(function (input) {
                var item = document.createElement("li"), link = document.createElement("a"); link.href = "#" + input.id;
                link.textContent = nameFor(input); link.addEventListener("click", function (event) { event.preventDefault(); reveal(input); input.focus(); });
                item.appendChild(link); list.appendChild(item);
            }); box.appendChild(list);
        }
    }
    function reveal(input) { var details = input.closest("details"); if (details) details.open = true; }
    function refreshSummary(form, button) {
        var box = form.querySelector("[data-inline-validation-summary]");
        if (box && !box.hidden) summary(form, relevant(form, button).filter(function (input) {
            var error = document.getElementById(input.id + "_field_error");
            return !input.validity.valid || !!error && error.hasAttribute("data-server-field-error");
        }));
    }
    function initialise(form) {
        if (form.dataset.inlineValidationReady) return; form.dataset.inlineValidationReady = "true";
        form.noValidate = true; form.classList.add("clinic-inline-validation");
        var submitter = null;
        form.addEventListener("click", function (event) {
            var button = event.target.closest("button[type='submit'],input[type='submit'],input[type='image']");
            if (button && form.contains(button)) submitter = button;
        }, true);
        controls(form).forEach(function (input) {
            var wrapper = input.closest("[data-required='true']");
            if (wrapper) { input.required = true; var g = wrapper.getAttribute("data-validation-group"); if (g) input.setAttribute("data-validation-group", g); }
            markers(input);
            if (document.getElementById(input.id + "_field_error")) render(input);
            input.addEventListener("blur", function () { if (visible(input)) { input.dataset.validationTouched = "true"; render(input); } });
            input.addEventListener("input", function () {
                var existing = document.getElementById(input.id + "_field_error"); if (existing) existing.removeAttribute("data-server-field-error");
                window.setTimeout(function () {
                    if (visible(input) && input.dataset.validationTouched) render(input);
                    if (input.id.endsWith("_NewPassword")) {
                        var confirm = form.querySelector("input[id$='_ConfirmPassword']");
                        if (confirm && confirm.dataset.validationTouched) render(confirm);
                    }
                    refreshSummary(form, submitter);
                }, 0);
            });
            input.addEventListener("change", function () {
                var existing = document.getElementById(input.id + "_field_error");
                if (existing) existing.removeAttribute("data-server-field-error");
                if (input.dataset.validationTouched) render(input);
                refreshSummary(form, submitter);
            });
            new MutationObserver(function () { markers(input); if (!input.required && !input.value) { var e = document.getElementById(input.id + "_field_error"); if (e) render(input); } }).observe(input, { attributes: true, attributeFilter: ["required"] });
        });
        form.addEventListener("invalid", function (event) { event.preventDefault(); }, true);
        form.addEventListener("submit", function (event) {
            var button = event.submitter || submitter;
            if (bypass(button)) return;
            var invalid = relevant(form, button).filter(function (input) { input.dataset.validationTouched = "true"; return !render(input); });
            summary(form, invalid, true);
            if (invalid.length) { event.preventDefault(); reveal(invalid[0]); invalid[0].focus(); }
        }, true);
    }
    function start() { document.querySelectorAll("form").forEach(initialise); }
    window.ClinicFormValidation = { initialise: start, isValid: isValid };
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", start); else start();
}());
