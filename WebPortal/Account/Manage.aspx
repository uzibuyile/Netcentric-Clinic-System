<%@ Page Title="My account" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Manage.aspx.cs" Inherits="clinic_management_web.AccountPages.Manage" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="account-page">
        <header class="account-page-header">
            <div>
                <a runat="server" href="~/portal" class="account-back">← Dashboard</a>
                <h1>My account</h1>
                <p>Review your details and manage your sign-in settings.</p>
            </div>
        </header>
        <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
        <asp:Literal runat="server" ID="Feedback" />
        <div class="account-grid">
            <section class="account-card account-personal" aria-labelledby="personal-heading">
                <h2 id="personal-heading">Personal details</h2>
                <asp:Literal runat="server" ID="Summary" />
                <asp:Literal runat="server" ID="PersonalDetailsNotice" />
                <asp:HiddenField runat="server" ID="ProfileIdentity" />
                <div class="row">
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfileBirthDate" Text="Date of birth" />
                        <asp:TextBox runat="server" ID="ProfileBirthDate" CssClass="form-control" TextMode="Date" data-id-birth-date="true" data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfileBirthDateError" />
                        <small class="field-help">
                            Check the year. You can correct the century to match your birth date.
                        </small>
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfileGender" Text="Gender" />
                        <asp:TextBox runat="server" ID="ProfileGender" CssClass="form-control" ReadOnly="true" data-id-gender="true" /><asp:Literal runat="server" ID="ProfileGenderError" />
                        <small class="field-help">
                            From your ID number.
                        </small>
                    </div>
                </div>
                <h3>
                    Address
                    <span class="account-optional">Optional</span>
                </h3>
                <p class="account-muted">You can add your address now or update it later.</p>
                <div class="form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="ProfileStreet" Text="Street address" />
                    <asp:TextBox runat="server" ID="ProfileStreet" CssClass="form-control" MaxLength="200" autocomplete="street-address" data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfileStreetError" />
                </div>
                <div class="row">
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfileSuburb" Text="Suburb" />
                        <asp:TextBox runat="server" ID="ProfileSuburb" CssClass="form-control" MaxLength="100" data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfileSuburbError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfileCity" Text="City" />
                        <asp:TextBox runat="server" ID="ProfileCity" CssClass="form-control" MaxLength="100" autocomplete="address-level2" data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfileCityError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfileProvince" Text="Province" />
                        <asp:TextBox runat="server" ID="ProfileProvince" CssClass="form-control" MaxLength="100" autocomplete="address-level1" data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfileProvinceError" />
                    </div>
                    <div class="col-md-6 form-group mb-3">
                        <asp:Label runat="server" AssociatedControlID="ProfilePostal" Text="Postal code" />
                        <asp:TextBox
                            runat="server"
                            ID="ProfilePostal"
                            CssClass="form-control"
                            MaxLength="20"
                            inputmode="numeric"
                            data-digits-only="true"
                            autocomplete="postal-code"
                            data-validation-group="Profile" /><asp:Literal runat="server" ID="ProfilePostalError" />
                    </div>
                </div>
                <asp:Button
                    runat="server"
                    ID="SaveDetailsButton"
                    Text="Save personal details"
                    OnClick="SavePersonalDetails"
                    CssClass="btn btn-primary"
                    data-form-loading="true"
                    data-validation-group="Profile" />
            </section>
            <div class="account-side">
                <section class="account-card" aria-labelledby="signin-heading">
                    <h2 id="signin-heading">Sign-in and security</h2>
                    <asp:Literal runat="server" ID="ContactSummary" />
                    <div class="account-actions">
                        <a runat="server" href="~/Account/ChangeEmail.aspx" class="btn btn-outline-primary">Change email</a>
                        <a runat="server" href="~/Account/ManagePassword.aspx" class="btn btn-outline-primary">Change password</a>
                    </div>
                    <div class="account-actions">
                        <asp:Button
                            runat="server"
                            ID="VerifyEmail"
                            Text="Verify email"
                            CommandArgument="Email"
                            OnClick="VerifyExistingContact"
                            CssClass="btn btn-outline-primary"
                            CausesValidation="false"
                            formnovalidate="formnovalidate"
                            />
                    </div>
                </section>
                <asp:Panel runat="server" ID="Preferences" CssClass="account-card">
                    <h2>Appointment messages</h2>
                    <p>
                        <asp:CheckBox runat="server" ID="AppointmentEmail" Text=" Receive appointment emails" /><asp:Literal runat="server" ID="AppointmentEmailError" />
                    </p>
                    <asp:Button
                        runat="server"
                        Text="Save message preference"
                        OnClick="SavePreferences"
                        CssClass="btn btn-outline-primary"
                        CausesValidation="false"
                        formnovalidate="formnovalidate"
                        />
                </asp:Panel>
                <section class="account-card account-workspace" aria-label="Your workspace">
                    <h2>Your workspace</h2>
                    <p>Return to your clinic information and appointments.</p>
                    <a runat="server" href="~/portal" class="btn btn-outline-primary">Open dashboard</a>
                    <asp:Button
                        runat="server"
                        ID="SwitchButton"
                        Text="Switch workspace"
                        OnClick="SwitchWorkspace"
                        CssClass="btn btn-outline-primary"
                        CausesValidation="false"
                        formnovalidate="formnovalidate"
                        />
                </section>
            </div>
        </div>
        <details runat="server" ID="AdvancedSettings" class="account-advanced">
            <summary>
                Advanced account settings
            </summary>
            <div class="account-card">
                <h2>Delete account</h2>
                <p>This disables sign-in for all your profiles. Your clinic records are retained.</p>
                <p>You will be signed out immediately. Contact the clinic if you later need access restored.</p>
                <div class="form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="DeletePassword" Text="Current password" CssClass="field-label-required" />
                    <asp:TextBox
                        runat="server"
                        ID="DeletePassword"
                        CssClass="form-control"
                        TextMode="Password"
                        autocomplete="current-password"
                        MaxLength="128"
                        data-validation-group="Disable" required="required" aria-required="true" /><asp:Literal runat="server" ID="DeletePasswordError" />
                </div>
                <p>
                    <asp:CheckBox runat="server" ID="DeleteConfirmation" Text=" I understand that this will disable my sign-in." CssClass="required-checkbox" data-required="true" data-validation-group="Disable" /><asp:Literal runat="server" ID="DeleteConfirmationError" />
                </p>
                <asp:Button
                    runat="server"
                    ID="DeleteAccountButton"
                    Text="Disable sign-in"
                    OnClick="DeleteAccount"
                    CssClass="btn btn-outline-danger"
                    CausesValidation="false"
                    data-validation-group="Disable" data-form-loading="true" />
            </div>
        </details>
    </main>
</asp:Content>
