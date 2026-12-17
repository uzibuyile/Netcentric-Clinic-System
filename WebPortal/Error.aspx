<%@ Page Title="Page unavailable" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="clinic_management_web.GenericErrorPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro utility-page-intro" aria-labelledby="error-heading">
        <div class="container clinic-container">
            <h1 id="error-heading">This page could not be loaded.</h1>
            <p>
                <asp:Literal ID="FailureReason" runat="server" />
            </p>
        </div>
    </section>
    <section class="section pt-0">
        <div class="container clinic-container">
            <h2>Continue from a fresh page</h2>
            <p>
                Open your
                <a runat="server" href="~/portal">dashboard</a>
                to check the latest information, or return to the
                <a runat="server" href="~/">home page</a>
                . For assistance,
                <a runat="server" href="~/Contact.aspx">contact the clinic</a>
                for assistance.
            </p>
        </div>
    </section>
</asp:Content>
