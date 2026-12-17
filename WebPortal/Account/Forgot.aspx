<%@ Page Title="Account recovery" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Forgot.aspx.cs" Inherits="clinic_management_web.AccountPages.Forgot" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>
                    <asp:Literal runat="server" ID="RecoveryTitle" />
                </h1>
                <p>Use your registered email address.</p>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Identifier" Text="Email address" CssClass="field-label-required" />
                <asp:TextBox runat="server" ID="Identifier" CssClass="form-control" TextMode="Email" autocomplete="username" MaxLength="254" required="required" aria-required="true" /><asp:Literal runat="server" ID="IdentifierError" />
            </div>
            <asp:Button runat="server" ID="SubmitButton" Text="Continue" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
            <div class="register-text">
                <a runat="server" href="~/sign-in">Return to sign in</a>
            </div>
        </section>
    </main>
</asp:Content>
