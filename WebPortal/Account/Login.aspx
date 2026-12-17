<%@ Page Title="Sign in" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Login.aspx.cs" Inherits="clinic_management_web.AccountPages.Login" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Sign in</h1>
                <p>Access your appointments and clinic information securely.</p>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Identifier" Text="Email address" CssClass="field-label-required" />
                <asp:TextBox runat="server" ID="Identifier" CssClass="form-control" TextMode="Email" autocomplete="username" MaxLength="254" required="required" aria-required="true" /><asp:Literal runat="server" ID="IdentifierError" />
            </div>
            <div class="form-group mb-3">
                <div class="auth-field-header">
                    <asp:Label runat="server" AssociatedControlID="Password" Text="Password" CssClass="field-label-required" />
                    <a runat="server" href="~/forgot-password">Reset password</a>
                </div>
                <asp:TextBox
                    runat="server"
                    ID="Password"
                    CssClass="form-control"
                    TextMode="Password"
                    autocomplete="current-password"
                    MaxLength="128"
                    placeholder="Enter your password"
                    required="required" aria-required="true" /><asp:Literal runat="server" ID="PasswordError" />
            </div>
            <asp:Button runat="server" ID="SubmitButton" Text="Sign in" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
            <div class="auth-action-divider">
                or
            </div>
            <a runat="server" href="~/activate-account" class="btn btn-outline-primary login-button">Activate account</a>
            <div class="register-text">
                <a runat="server" href="~/register">Create account</a>
            </div>
        </section>
    </main>
</asp:Content>
