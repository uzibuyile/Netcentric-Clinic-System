<%@ Page Title="Account updated" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="ResetPasswordConfirmation.aspx.cs" Inherits="clinic_management_web.AccountPages.ResetPasswordConfirmation" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Account updated</h1>
            </header>
            <asp:Literal runat="server" ID="Feedback" />
            <p>Your account has been updated. You can now sign in.</p>
            <p>
                <a runat="server" href="~/sign-in">Sign in</a>
            </p>
        </section>
    </main>
</asp:Content>
