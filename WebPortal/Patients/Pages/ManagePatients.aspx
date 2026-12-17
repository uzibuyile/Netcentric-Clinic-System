<%@ Page Title="Patient lookup" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ManagePatients.aspx.cs" Inherits="clinic_management_web.ManagePatients" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="portal-section">
        <h1>Access restricted</h1>
        <p>This operation is performed in the clinic desktop application.</p>
        <a runat="server" href="~/records/patients">Open patient lookup</a>
    </section>
</asp:Content>
