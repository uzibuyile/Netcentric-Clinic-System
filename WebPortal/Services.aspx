<%@ Page Title="Clinic services" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="Services.aspx.cs" Inherits="clinic_management_web.Services" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro" aria-labelledby="services-heading">
        <div class="container clinic-container">
            <h1 id="services-heading">The right starting point for everyday care.</h1>
            <p>
                This page helps you prepare for routine clinic care. Please call 031 262 4912 before travelling to confirm the service you need and its availability.
            </p>
        </div>
    </section>
    <section class="section pt-0" aria-label="Available clinic services">
        <div class="container clinic-container">
            <asp:Literal ID="ServicesStatusLiteral" runat="server" />
            <asp:Panel ID="ServicesEmptyPanel" runat="server" Visible="false" CssClass="services-empty">
                We are unable to show service information right now. Please contact the clinic for guidance before booking.
            </asp:Panel>
            <div class="service-page-grid">
                <asp:Repeater ID="ServicesRepeater" runat="server">
                    <ItemTemplate>
                        <article class="service-page-card">
                            <h2>
                                <%#: Eval("Name") %>
                            </h2>
                            <p>
                                <%#: Eval("Description") %>
                            </p>
                            <div class="service-meta">
                                <span>
                                    <%#: Eval("DepartmentLabel") %>
                                </span>
                                <span>
                                    <%#: Eval("DurationLabel") %>
                                </span>
                            </div>
                            <a class="service-action" runat="server" href="~/appointments/book">Request an appointment</a>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
                <aside class="booking-callout" aria-labelledby="booking-heading">
                    <h2 id="booking-heading">Ready to make an appointment?</h2>
                    <p>Sign in to view appointment options. Please call the clinic before travelling to confirm service availability.</p>
                    <a class="btn-clinic-primary" runat="server" href="~/sign-in">Patient sign in</a>
                    <small>
                        Online booking is for non-emergency clinic care only.
                    </small>
                </aside>
            </div>
        </div>
    </section>
</asp:Content>
