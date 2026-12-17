(function () {
    "use strict";
    var icon = '<svg class="password-toggle-icon" viewBox="0 0 24 24" aria-hidden="true">' +
        '<g class="password-eye-open"><path d="M2.5 12s3.5-6 9.5-6 9.5 6 9.5 6-3.5 6-9.5 6-9.5-6-9.5-6Z"/><circle cx="12" cy="12" r="2.75"/></g>' +
        '<g class="password-eye-closed"><path d="M3 9c2.4 4.7 5.4 7 9 7s6.6-2.3 9-7"/><path d="m3 15 2.7-2.7M9 20l1-4M15 20l-1-4M21 15l-2.7-2.7"/></g></svg>';
    function update(input, toggle) {
        var visible = input.type === "text";
        toggle.classList.toggle("is-visible", visible);
        toggle.classList.toggle("is-hidden", !visible);
        toggle.setAttribute("aria-label", visible ? "Hide password" : "Show password");
        toggle.setAttribute("aria-pressed", String(visible));
        toggle.setAttribute("title", visible ? "Hide password" : "Show password");
        if (input.id) toggle.setAttribute("aria-controls", input.id);
    }
    function initialise() {
        document.querySelectorAll("input[type='password'], input[data-password-input]").forEach(function (input) {
            input.setAttribute("data-password-input", "true");
            var wrapper = input.closest(".password-control");
            if (!wrapper) {
                wrapper = document.createElement("div");
                wrapper.className = "password-control";
                input.parentNode.insertBefore(wrapper, input);
                wrapper.appendChild(input);
            }
            var toggle = wrapper.querySelector("[data-password-toggle]");
            if (!toggle) {
                toggle = document.createElement("button");
                toggle.type = "button";
                toggle.className = "password-toggle";
                toggle.setAttribute("data-password-toggle", "true");
                wrapper.appendChild(toggle);
            }
            if (toggle.dataset.passwordToggleReady !== "true") {
                toggle.innerHTML = icon;
                toggle.dataset.passwordToggleReady = "true";
                toggle.addEventListener("click", function () {
                    input.type = input.type === "password" ? "text" : "password";
                    update(input, toggle);
                });
            }
            update(input, toggle);
        });
    }
    function initialisePasswordValidation() {
        var password = document.querySelector("input[id$='_NewPassword']");
        var confirmation = document.querySelector("input[id$='_ConfirmPassword']");
        if (!password) return;
        function validate() {
            var value = password.value, error = "";
            if (value.length && value.length < 8) error = "Use at least 8 password characters.";
            else if (value.length > 128) error = "Password exceeds 128 characters.";
            else if (value && !/\p{Lu}/u.test(value)) error = "Add an uppercase letter.";
            else if (value && !/\p{Ll}/u.test(value)) error = "Add a lowercase letter.";
            else if (value && !/\p{Nd}/u.test(value)) error = "Add a number to your password.";
            password.setCustomValidity(error);
            if (confirmation) confirmation.setCustomValidity(confirmation.value && confirmation.value !== value ? "The passwords do not match." : "");
        }
        password.addEventListener("input", validate);
        if (confirmation) confirmation.addEventListener("input", validate);
        validate();
    }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialisePasswordValidation);
    else initialisePasswordValidation();
    function initialiseNameInputs() {
        document.querySelectorAll("input[id$='_FirstName'], input[id$='_LastName'], input[id$='_FullName']").forEach(function (input) {
            if (input.dataset.nameInputReady) return;
            input.dataset.nameInputReady = "true";
            function sanitise() {
                input.value = input.value.replace(/[^\p{L}\p{M} '\u2019-]/gu, "");
                input.setCustomValidity(input.value.trim() ? "" : "Enter your " + (input.id.endsWith("_LastName") ? "surname." : input.id.endsWith("_FullName") ? "name." : "first name."));
            }
            input.addEventListener("beforeinput", function (event) {
                if (!event.isComposing && event.inputType === "insertText" && event.data && /[^\p{L}\p{M} '\u2019-]/u.test(event.data)) event.preventDefault();
            });
            input.addEventListener("input", sanitise);
            input.addEventListener("blur", sanitise);
        });
    }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialiseNameInputs);
    else initialiseNameInputs();
    window.ClinicPasswordToggles = { initialise: initialise };
    // Live regions announce errors without the browser's focus outline around the message.
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialise);
    else initialise();
}());
(function () {
    "use strict";
    function initialiseIdentityDetails() {
        var identity = document.querySelector("input[id$='_IdNumber'], input[id$='_ProfileIdentity']");
        var birth = document.querySelector("[data-id-birth-date]");
        var gender = document.querySelector("[data-id-gender]");
        if (!identity || !birth || !gender) return;
        var previous = identity.value;
        function parse(value) {
            if (!/^[0-9]{13}$/.test(value)) return null;
            var sum = 0, twice = true;
            for (var index = 11; index >= 0; index--) {
                var digit = Number(value[index]);
                if (twice) { digit *= 2; if (digit > 9) digit -= 9; }
                sum += digit; twice = !twice;
            }
            if ((10 - sum % 10) % 10 !== Number(value[12]) || !/[01]/.test(value[10])) return null;
            var today = new Date(), yy = Number(value.slice(0, 2)), month = Number(value.slice(2, 4)), day = Number(value.slice(4, 6));
            var year = Math.floor(today.getFullYear() / 100) * 100 + yy;
            if (year > today.getFullYear() || (year === today.getFullYear() && (month > today.getMonth() + 1 || month === today.getMonth() + 1 && day > today.getDate()))) year -= 100;
            var date = new Date(year, month - 1, day);
            if (date.getFullYear() !== year || date.getMonth() !== month - 1 || date.getDate() !== day) return null;
            return { date: String(year).padStart(4, "0") + "-" + value.slice(2, 4) + "-" + value.slice(4, 6), gender: Number(value[6]) >= 5 ? "Male" : "Female" };
        }
        function validateBirth() {
            var result = parse(identity.value.replace(/\D/g, ""));
            var error = "";
            if (result && birth.value) {
                var prefix = birth.value.slice(2, 4) + birth.value.slice(5, 7) + birth.value.slice(8, 10);
                if (prefix !== identity.value.slice(0, 6)) error = "Date of birth must match your ID.";
                else {
                    var entered = new Date(birth.value + "T00:00:00");
                    var today = new Date(); today.setHours(0, 0, 0, 0);
                    if (entered > today) error = "Date of birth cannot be in the future.";
                }
            }
            birth.setCustomValidity(error);
        }
        function update(initial) {
            var value = identity.value.replace(/\D/g, ""), result = parse(value);
            if (identity.type !== "hidden") identity.value = value;
            if (result) {
                if (!birth.value || (!initial && value !== previous)) birth.value = result.date;
                gender.value = result.gender;
            } else if (identity.type !== "hidden") {
                birth.value = ""; gender.value = "";
            }
            previous = value;
            validateBirth();
        }
        identity.addEventListener("input", function () { update(false); });
        birth.addEventListener("input", validateBirth);
        update(true);
    }
    function initialiseAddressFields() {
        var street = document.querySelector("input[id$='_Street'], input[id$='_ProfileStreet']");
        if (!street) return;
        var prefix = street.id.endsWith("_ProfileStreet") ? "Profile" : "";
        function field(name) { return document.querySelector("input[id$='_" + prefix + name + "']"); }
        var suburb = field("Suburb"), city = field("City"), province = field("Province");
        var postal = document.querySelector("input[id$='_PostalCode'], input[id$='_ProfilePostal']");
        var inputs = [street, suburb, city, province, postal].filter(Boolean);
        function validate() {
            var hasAddress = inputs.some(function (input) { return input.value.trim().length > 0; });
            [street, city, province].forEach(function (input) {
                input.required = hasAddress;
            });
        }
        inputs.forEach(function (input) {
            input.addEventListener("input", validate);
            input.addEventListener("invalid", function () { var details = input.closest("details"); if (details) details.open = true; });
        });
        validate();
    }
    function initialise() { initialiseIdentityDetails(); initialiseAddressFields(); }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialise);
    else initialise();
}());

(function () {
    "use strict";

    function initialisePhoneAvailability() {
        document.querySelectorAll("[data-phone-verification-unavailable]").forEach(function (notice) {
            var field = notice.closest(".form-group");
            var input = field ? field.querySelector("[data-phone-input]") : null;
            if (!input) return;

            function updateNotice() {
                var digits = input.value.replace(/\D/g, "");
                // The optional control may contain just the automatic +27 prefix.
                notice.hidden = digits.length === 0 || digits === "27";
            }

            input.addEventListener("input", updateNotice);
            input.addEventListener("change", updateNotice);
            updateNotice();
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialisePhoneAvailability);
    } else {
        initialisePhoneAvailability();
    }
}());
