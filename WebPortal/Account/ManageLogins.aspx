<%@ Page Title="Sign-in methods" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="ManageLogins.aspx.cs" Inherits="clinic_management_web.AccountPages.ManageLogins" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Sign-in methods</h1>
            </header>
            <asp:Literal runat="server" ID="Feedback" />
            <p>Sign in with your verified email address.</p>
            <p>
                <a runat="server" href="~/account">Manage my account</a>
            </p>
        </section>
    </main>
</asp:Content>
