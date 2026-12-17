<%@ Page Title="Enquiry received" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="ContactReceived.aspx.cs" Inherits="clinic_management_web.ContactReceivedPage" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro" aria-labelledby="received-heading">
        <div class="container clinic-container">
            <h1 id="received-heading">Thank you. Your enquiry is with the clinic.</h1>
            <p>Your general enquiry has been received. The clinic team will respond using the email address you provided.</p>
            <p>Refreshing this page will not send your enquiry again.</p>
            <a runat="server" href="~/Default.aspx" class="btn btn-clinic-primary">Return to home</a>
            <a runat="server" href="~/Contact.aspx" class="btn btn-clinic-outline">Contact information</a>
        </div>
    </section>
</asp:Content>
