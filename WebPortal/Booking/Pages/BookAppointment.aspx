<%@ Page Title="Book Appointment" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="BookAppointment.aspx.cs" Inherits="clinic_management_web.BookAppointment" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="portal-section">
        <a runat="server" href="~/portal">← Dashboard</a>
        <h1>Book an appointment</h1>
        <p>Choose an available doctor, date and time. Each visit reserves 60 minutes.</p>
        <asp:Panel ID="BookingFeedback" runat="server" Visible="false" CssClass="alert" role="status" />
        <asp:Panel ID="BookingFields" runat="server">
            <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
            <div class="portal-form-grid">
                <div>
                    <asp:Label runat="server" AssociatedControlID="BookingDoctor" Text="Doctor" CssClass="field-label-required" />
                    <asp:DropDownList
                        ID="BookingDoctor"
                        runat="server"
                        CssClass="form-select"
                        AutoPostBack="true"
                        OnSelectedIndexChanged="RefreshAvailability"
                        CausesValidation="false"
                        required="required" aria-required="true" data-validation-group="Booking" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="BookingDate" Text="Date" CssClass="field-label-required" />
                    <asp:TextBox
                        ID="BookingDate"
                        runat="server"
                        TextMode="Date"
                        CssClass="form-control"
                        AutoPostBack="true"
                        OnTextChanged="RefreshAvailability"
                        required="required" aria-required="true" data-validation-group="Booking" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="BookingTime" Text="Available time" CssClass="field-label-required" />
                    <asp:DropDownList ID="BookingTime" runat="server" CssClass="form-select" required="required" aria-required="true" data-validation-group="Booking" />
                </div>
                <div>
                    <asp:Label runat="server" AssociatedControlID="BookingReason" Text="Reason for your visit" CssClass="field-label-required" />
                    <asp:TextBox ID="BookingReason" runat="server" MaxLength="500" CssClass="form-control" required="required" aria-required="true" data-validation-group="Booking" />
                </div>
            </div>
            <p>
                <asp:CheckBox ID="BookingConfirmation" runat="server" Text=" I confirm these appointment details." CssClass="required-checkbox" data-required="true" data-validation-group="Booking" />
            </p>
            <asp:Button
                runat="server"
                ID="SubmitBooking"
                Text="Confirm appointment"
                OnClick="SubmitBooking_Click"
                CssClass="btn btn-primary"
                data-form-loading="true"
                data-validation-group="Booking" />
            <a runat="server" href="~/appointments" class="btn btn-secondary">View appointments</a>
        </asp:Panel>
    </section>
</asp:Content>
