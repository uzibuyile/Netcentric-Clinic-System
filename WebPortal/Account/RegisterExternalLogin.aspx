<%@ Page Title="Clinic account" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RegisterExternalLogin.aspx.cs" Inherits="clinic_management_web.AccountPages.RegisterExternalLogin" %>
<asp:Content runat="server" ID="BodyContent" ContentPlaceHolderID="MainContent">
    <main class="login-container">
        <section class="login-card">
            <header class="login-header">
                <h1>Clinic account</h1>
            </header>
            <asp:Literal runat="server" ID="Feedback" />
            <p>Sign in to your clinic account.</p>
            <p>
                <a runat="server" href="~/sign-in">Sign in</a>
            </p>
        </section>
    </main>
</asp:Content>
