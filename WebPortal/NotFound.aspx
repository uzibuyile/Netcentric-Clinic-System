<%@ Page Title="Page not found" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="NotFound.aspx.cs" Inherits="clinic_management_web.PageNotFound" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro utility-page-intro" aria-labelledby="not-found-heading">
        <div class="container clinic-container">
            <h1 id="not-found-heading">This page is no longer available.</h1>
            <p>The link may be out of date, or the page may have moved. You can continue using the clinic website below.</p>
        </div>
    </section>
    <section class="section pt-0">
        <div class="container clinic-container">
            <aside class="utility-callout">
                <h2>Try one of these</h2>
                <p>
                    Return to the
                    <a runat="server" href="~/Default.aspx">home page</a>
                    , check the
                    <a runat="server" href="~/FAQ.aspx">FAQ</a>
                    , or reach us through the
                    <a runat="server" href="~/Contact.aspx">Contact page</a>
                    .
                </p>
            </aside>
        </div>
    </section>
</asp:Content>
