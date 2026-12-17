<%@ Page Title="Verify your contact" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="VerifyPhoneNumber.aspx.cs" Inherits="clinic_management_web.AccountPages.VerifyPhoneNumber" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Verify your contact</h1>
                <p>Verify ownership of your contact to continue.</p>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <asp:Panel runat="server" ID="VerificationPanel">
                <p>
                    <asp:Literal runat="server" ID="Destination" />
                </p>
                <div class="form-group mb-3">
                    <asp:Label runat="server" AssociatedControlID="Code" Text="Six-digit verification code" CssClass="field-label-required" />
                    <asp:TextBox
                        runat="server"
                        ID="Code"
                        required="required"
                        data-digits-only="true"
                        data-exact-digits="6"
                        CssClass="form-control"
                        TextMode="SingleLine"
                        autocomplete="one-time-code"
                        MaxLength="6"
                        inputmode="numeric"
                        pattern="[0-9]{6}"
                        aria-required="true" /><asp:Literal runat="server" ID="CodeError" />
                </div>
                <asp:Panel runat="server" ID="NewPasswordPanel">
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
                </asp:Panel>
                <asp:Button runat="server" ID="SubmitButton" Text="Continue" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
                <asp:Button
                    runat="server"
                    ID="ResendButton"
                    Text="Send another code"
                    OnClick="Resend"
                    CssClass="btn btn-outline-secondary"
                    CausesValidation="false"
                    formnovalidate="formnovalidate"
                    />
                <p data-resend-message="true" role="status" aria-live="polite"></p>
            </asp:Panel>
            <div class="register-text">
                <a runat="server" href="~/sign-in">Return to sign in</a>
            </div>
        </section>
    </main>
</asp:Content>
