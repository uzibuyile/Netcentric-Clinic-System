<%@ Page Title="Change email address" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="ChangeEmail.aspx.cs" Inherits="clinic_management_web.AccountPages.ChangeEmail" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Change email address</h1>
            </header>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <asp:Literal runat="server" ID="Feedback" />
            <div class="form-group mb-3">
                <asp:Label runat="server" AssociatedControlID="Identifier" Text="Email address" CssClass="field-label-required" />
                <asp:TextBox runat="server" ID="Identifier" CssClass="form-control" TextMode="Email" autocomplete="username" MaxLength="254" required="required" aria-required="true" /><asp:Literal runat="server" ID="IdentifierError" />
            </div>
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
            <asp:Button runat="server" ID="SubmitButton" Text="Continue" OnClick="Submit" CssClass="btn btn-primary login-button" data-form-loading="true" />
            <p>Your existing contact remains until the new contact is verified.</p>
        </section>
    </main>
</asp:Content>
