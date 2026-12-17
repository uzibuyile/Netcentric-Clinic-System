<%@ Page Title="Clinic portal" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ReadOnly.aspx.cs" Inherits="clinic_management_web.PortalReadOnly" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="portal-section">
        <a runat="server" href="~/portal" class="portal-back">← Dashboard</a>
        <h1>
            <asp:Literal ID="ViewHeading" runat="server" />
        </h1>
        <p>
            <asp:Literal ID="ViewIntroduction" runat="server" />
        </p>
        <asp:Panel ID="ViewNotice" runat="server" Visible="false" CssClass="alert" role="status" />
        <asp:Panel ID="ViewFilters" runat="server" CssClass="portal-filters">
            <div>
                <asp:Label runat="server" AssociatedControlID="ViewSearch" Text="Search or task status" />
                <asp:TextBox ID="ViewSearch" runat="server" MaxLength="100" CssClass="form-control" />
            </div>
            <asp:Panel ID="DateFilters" runat="server" CssClass="portal-filters">
                <div>
                    <asp:Label runat="server" AssociatedControlID="FromDate" Text="From date" />
                    <asp:TextBox ID="FromDate" runat="server" TextMode="Date" CssClass="form-control" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="UntilDate" Text="Until date" />
                    <asp:TextBox ID="UntilDate" runat="server" TextMode="Date" CssClass="form-control" />
                </div>
            </asp:Panel>
            <asp:Button
                ID="FilterView"
                runat="server"
                Text="Apply filters"
                CssClass="btn btn-primary"
                OnClick="FilterView_Click"
                data-form-loading="true"
                />
        </asp:Panel>
        <div class="table-responsive">
            <asp:GridView
                ID="ViewGrid"
                runat="server"
                AutoGenerateColumns="true"
                CssClass="table appointment-table"
                EmptyDataText="No matching records."
                GridLines="None"
                />
        </div>
        <h2>
            <asp:Literal ID="DetailHeading" runat="server" />
        </h2>
        <div class="table-responsive">
            <asp:GridView
                ID="DetailGrid"
                runat="server"
                AutoGenerateColumns="true"
                CssClass="table appointment-table"
                EmptyDataText="No matching records."
                GridLines="None"
                />
        </div>
    </section>
</asp:Content>
