<%@ Page Title="Appointments" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="ManageAppointments.aspx.cs" Inherits="clinic_management_web.ManageAppointments" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="portal-section">
        <a runat="server" href="~/portal">← Dashboard</a>
        <h1>Appointments</h1>
        <p>Review appointment history and current clinic status.</p>
        <asp:Panel ID="AppointmentFeedback" runat="server" Visible="false" CssClass="alert" role="status" />
        <div class="portal-filters">
            <asp:Label runat="server" AssociatedControlID="AppointmentFilter" Text="Show" />
            <asp:DropDownList
                ID="AppointmentFilter"
                runat="server"
                CssClass="form-select"
                AutoPostBack="true"
                OnSelectedIndexChanged="FilterAppointments">
                <asp:ListItem Value="Upcoming">Upcoming</asp:ListItem>
                <asp:ListItem Value="Today">Today</asp:ListItem>
                <asp:ListItem Value="All">All history</asp:ListItem>
                <asp:ListItem>Completed</asp:ListItem>
                <asp:ListItem>Cancelled</asp:ListItem>
                <asp:ListItem>Missed</asp:ListItem>
            </asp:DropDownList>
            <asp:HyperLink
                ID="NewAppointmentLink"
                runat="server"
                NavigateUrl="~/appointments/book"
                CssClass="btn btn-primary"
                Text="New appointment"
                />
        </div>
        <div class="table-responsive">
            <asp:GridView
                ID="AppointmentList"
                runat="server"
                AutoGenerateColumns="false"
                GridLines="None"
                CssClass="table appointment-table"
                EmptyDataText="No appointments match this view."
                OnRowCommand="AppointmentCommand"
                OnRowDataBound="AppointmentRow">
                <Columns>
                    <asp:BoundField DataField="PatientName" HeaderText="Patient" />
                    <asp:BoundField DataField="DoctorName" HeaderText="Doctor" />
                    <asp:BoundField DataField="AppointmentDate" HeaderText="Date" DataFormatString="{0:dd MMM yyyy}" />
                    <asp:BoundField DataField="AppointmentTime" HeaderText="Time" />
                    <asp:BoundField DataField="DisplayStatus" HeaderText="Status" />
                    <asp:TemplateField HeaderText="Actions">
                        <ItemTemplate>
                            <asp:LinkButton
                                ID="RescheduleAction"
                                runat="server"
                                Text="Reschedule"
                                CommandName="Reschedule"
                                CommandArgument='<%# Eval("Id") %>'
                                CssClass="btn btn-sm btn-outline-primary"
                                CausesValidation="false"
                                />
                            <asp:LinkButton
                                ID="CancelAction"
                                runat="server"
                                Text="Cancel"
                                CommandName="CancelAppointment"
                                CommandArgument='<%# Eval("Id") %>'
                                CssClass="btn btn-sm btn-outline-danger"
                                CausesValidation="false"
                                OnClientClick="return confirm('Cancel this appointment?');"
                                />
                            <asp:HyperLink
                                ID="ClinicalAction"
                                runat="server"
                                Text="Clinical history"
                                NavigateUrl='<%# "~/clinical?appointment=" + Eval("Id") %>'
                                />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
        <asp:Panel ID="RescheduleForm" runat="server" Visible="false">
            <h2>Reschedule appointment</h2>
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <div class="portal-form-grid">
                <div>
                    <asp:Label runat="server" AssociatedControlID="RescheduleDoctor" Text="Doctor" CssClass="field-label-required" />
                    <asp:DropDownList
                        ID="RescheduleDoctor"
                        runat="server"
                        CssClass="form-select"
                        AutoPostBack="true"
                        OnSelectedIndexChanged="RefreshReschedule"
                        required="required" aria-required="true" data-validation-group="Reschedule" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="RescheduleDate" Text="Date" CssClass="field-label-required" />
                    <asp:TextBox
                        ID="RescheduleDate"
                        runat="server"
                        TextMode="Date"
                        CssClass="form-control"
                        AutoPostBack="true"
                        OnTextChanged="RefreshReschedule"
                        required="required" aria-required="true" data-validation-group="Reschedule" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="RescheduleTime" Text="Time" CssClass="field-label-required" />
                    <asp:DropDownList ID="RescheduleTime" runat="server" CssClass="form-select" required="required" aria-required="true" data-validation-group="Reschedule" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="RescheduleReason" Text="Reason" CssClass="field-label-required" />
                    <asp:TextBox ID="RescheduleReason" runat="server" MaxLength="500" CssClass="form-control" required="required" aria-required="true" data-validation-group="Reschedule" />
                </div>
            </div>
            <asp:Button
                ID="ConfirmReschedule"
                runat="server"
                Text="Confirm new appointment time"
                OnClick="ConfirmReschedule_Click"
                CssClass="btn btn-primary"
                data-form-loading="true"
                data-validation-group="Reschedule" />
        </asp:Panel>
    </section>
</asp:Content>
