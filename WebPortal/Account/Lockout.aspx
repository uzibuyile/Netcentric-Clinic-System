<%@ Page Title="Sign-in temporarily unavailable" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Lockout.aspx.cs" Inherits="clinic_management_web.AccountPages.Lockout" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Sign-in temporarily unavailable</h1>
            </header>
            <asp:Literal runat="server" ID="Feedback" />
            <p>After five failed passwords, sign in is locked for 15 minutes. You can reset your password using a verified contact.</p>
            <p>
                <a runat="server" href="~/forgot-password">Reset password</a>
                ·
                <a runat="server" href="~/sign-in">Sign in</a>
            </p>
        </section>
    </main>
</asp:Content>
