<%@ Page Title="Register as a patient" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Register.aspx.cs" Inherits="clinic_management_web.AccountPages.Register" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="registration-container">
        <section class="registration-card">
            <header class="registration-header">
                <h1>Register as a patient</h1>
                <p>Use this form if you are new to Reservoir Hills Clinic.</p>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <div class="row">
                <div class="col-md-6">
                    <div class="form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="FirstName" Text="First name" CssClass="field-label-required" />
                        <asp:TextBox
                            runat="server"
                            ID="FirstName"
                            required="required"
                            CssClass="form-control"
                            TextMode="SingleLine"
                            autocomplete="given-name"
                            MaxLength="100"
                            aria-required="true" /><asp:Literal runat="server" ID="FirstNameError" />
                    </div>
                </div>
                <div class="col-md-6">
                    <div class="form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="LastName" Text="Surname" CssClass="field-label-required" />
                        <asp:TextBox
                            runat="server"
                            ID="LastName"
                            required="required"
                            CssClass="form-control"
                            TextMode="SingleLine"
                            autocomplete="family-name"
                            MaxLength="100"
                            aria-required="true" /><asp:Literal runat="server" ID="LastNameError" />
                    </div>
                </div>
            </div>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="IdNumber" Text="South African ID number" CssClass="field-label-required" />
                <asp:TextBox
                    runat="server"
                    ID="IdNumber"
                    data-digits-only="true"
                    data-exact-digits="13"
                    pattern="[0-9]{13}"
                    required="required"
                    CssClass="form-control"
                    TextMode="SingleLine"
                    autocomplete="off"
                    MaxLength="13"
                    inputmode="numeric"
                    aria-required="true" /><asp:Literal runat="server" ID="IdNumberError" />
            </div>
            <div class="row">
                <div class="col-md-6 form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="DateOfBirth" Text="Date of birth" />
                    <asp:TextBox runat="server" ID="DateOfBirth" TextMode="Date" CssClass="form-control" data-id-birth-date="true" /><asp:Literal runat="server" ID="DateOfBirthError" />
                    <small class="field-help">
                        Calculated from your ID. Check the year and correct the century if needed.
                    </small>
                </div>
                <div class="col-md-6 form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="Gender" Text="Gender" />
                    <asp:TextBox runat="server" ID="Gender" ReadOnly="true" CssClass="form-control" data-id-gender="true" /><asp:Literal runat="server" ID="GenderError" />
                </div>
            </div>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Phone" Text="Cellphone number (optional)" />
                <asp:TextBox
                    runat="server"
                    ID="Phone"
                    data-phone-input="true"
                    inputmode="tel"
                    TextMode="Phone"
                    CssClass="form-control"
                    autocomplete="tel"
                    MaxLength="30"
                    /><asp:Literal runat="server" ID="PhoneError" />
                <div data-phone-verification-unavailable="true" hidden>
                    <p class="field-help" role="status" aria-live="polite">Phone verification is currently not supported.</p>
                    <button type="button" class="btn btn-outline-primary" disabled aria-disabled="true">Send code</button>
                </div>
            </div>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Email" Text="Email address" CssClass="field-label-required" />
                <asp:TextBox runat="server" ID="Email" required="required" aria-required="true" CssClass="form-control" TextMode="Email" autocomplete="email" MaxLength="254" /><asp:Literal runat="server" ID="EmailError" />
            </div>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Race" Text="Race (optional)" />
                <asp:DropDownList runat="server" ID="Race" CssClass="form-select">
                    <asp:ListItem Value="">Prefer not to say</asp:ListItem>
                    <asp:ListItem>Black</asp:ListItem>
                    <asp:ListItem>Coloured</asp:ListItem>
                    <asp:ListItem>Indian or Asian</asp:ListItem>
                    <asp:ListItem>White</asp:ListItem>
                    <asp:ListItem>Other</asp:ListItem>
                </asp:DropDownList>
            </div>
            <details class="account-address-options">
                <summary>
                    Add an address (optional)
                </summary>
                <div class="form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="Street" Text="Street address" />
                    <asp:TextBox runat="server" ID="Street" CssClass="form-control" MaxLength="200" autocomplete="street-address" /><asp:Literal runat="server" ID="StreetError" />
                </div>
                <div class="row">
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="Suburb" Text="Suburb" />
                        <asp:TextBox runat="server" ID="Suburb" CssClass="form-control" MaxLength="100" /><asp:Literal runat="server" ID="SuburbError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="City" Text="City" />
                        <asp:TextBox runat="server" ID="City" CssClass="form-control" MaxLength="100" autocomplete="address-level2" /><asp:Literal runat="server" ID="CityError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="Province" Text="Province" />
                        <asp:TextBox runat="server" ID="Province" CssClass="form-control" MaxLength="100" autocomplete="address-level1" /><asp:Literal runat="server" ID="ProvinceError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="PostalCode" Text="Postal code" />
                        <asp:TextBox
                            runat="server"
                            ID="PostalCode"
                            CssClass="form-control"
                            MaxLength="20"
                            autocomplete="postal-code"
                            data-digits-only="true"
                            inputmode="numeric"
                            /><asp:Literal runat="server" ID="PostalCodeError" />
                    </div>
                </div>
            </details>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="NewPassword" Text="New password" CssClass="field-label-required" />
                <asp:TextBox
                    runat="server"
                    ID="NewPassword"
                    minlength="8"
                    required="required"
                    CssClass="form-control"
                    TextMode="Password"
                    autocomplete="new-password"
                    MaxLength="128"
                    aria-required="true" /><asp:Literal runat="server" ID="NewPasswordError" />
                <div
                    class="password-requirements-popover"
                    data-password-requirements="<%= ((System.Web.UI.WebControls.TextBox)Master.FindControl("MainContent").FindControl("NewPassword")).ClientID %>"
                    aria-live="polite"
                    aria-hidden="true">
                    <p>Your password needs:</p>
                    <ul class="password-requirements">
                        <li data-password-rule="length">At least 8 characters</li>
                        <li data-password-rule="lower">One lowercase letter</li>
                        <li data-password-rule="upper">One uppercase letter</li>
                        <li data-password-rule="number">One number</li>
                    </ul>
                </div>
            </div>
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="ConfirmPassword" Text="Confirm new password" CssClass="field-label-required" />
                <asp:TextBox
                    runat="server"
                    ID="ConfirmPassword"
                    required="required"
                    CssClass="form-control"
                    TextMode="Password"
                    autocomplete="new-password"
                    MaxLength="128"
                    aria-required="true" /><asp:Literal runat="server" ID="ConfirmPasswordError" />
            </div>
            <p>
                <asp:CheckBox runat="server" ID="PrivacyAck" Text=" I acknowledge the privacy policy and terms of use." CssClass="required-checkbox" data-required="true" /><asp:Literal runat="server" ID="PrivacyAckError" />
                <a runat="server" href="~/PrivacyPolicy.aspx">Privacy policy</a>
                ·
                <a runat="server" href="~/TermsOfUse.aspx">Terms</a>
            </p>
            <div>
                <div>
                    <asp:Button runat="server" ID="SubmitButton" Text="Continue" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
                </div>
                <div class="auth-action-divider">
                    or
                </div>
                <a runat="server" href="~/activate-account" class="btn btn-outline-primary login-button">Activate account</a>
                <div class="register-text">
                    <a runat="server" href="~/sign-in">Return to Sign In</a>
                </div>
            </div>
    </section>
</main>
</asp:Content>
