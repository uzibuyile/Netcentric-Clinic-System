<%@ Page Title="Change password" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="ManagePassword.aspx.cs" Inherits="clinic_management_web.AccountPages.ManagePassword" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Change password</h1>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="CurrentPassword" Text="Current password" CssClass="field-label-required" />
                <asp:TextBox
                    runat="server"
                    ID="CurrentPassword"
                    CssClass="form-control"
                    TextMode="Password"
                    autocomplete="current-password"
                    MaxLength="128"
                    placeholder="Enter your password"
                    required="required" aria-required="true" /><asp:Literal runat="server" ID="CurrentPasswordError" />
            </div>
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
            <asp:Button runat="server" ID="SubmitButton" Text="Continue" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
            <p>Changing your password signs you out and invalidates existing account sessions.</p>
        </section>
    </main>
</asp:Content>
