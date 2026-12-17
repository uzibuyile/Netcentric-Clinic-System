<%@ Page Title="Contact verification" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="TwoFactorAuthenticationSignIn.aspx.cs" Inherits="clinic_management_web.AccountPages.TwoFactorAuthenticationSignIn" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Contact verification</h1>
            </header>
            <asp:Literal runat="server" ID="Feedback" />
            <p>Continue the verification request you started.</p>
            <p>
                <a runat="server" href="~/Account/Confirm.aspx">Continue verification</a>
            </p>
        </section>
    </main>
</asp:Content>
