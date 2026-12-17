<%@ Page Title="Terms of use" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="TermsOfUse.aspx.cs" Inherits="clinic_management_web.TermsOfUse" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro legal-page-intro" aria-labelledby="terms-heading">
        <div class="container clinic-container">
            <h1 id="terms-heading">Terms of use</h1>
            <p>By creating an account or booking through this portal, you agree to these terms of use.</p>
        </div>
    </section>
    <section class="section pt-0 legal-page">
        <div class="container clinic-container">
            <div class="utility-grid">
                <article class="utility-card">
                    <h2>Accurate information</h2>
                    <p>
                        Provide your own correct details when registering or booking. Do not create an account using someone else's identity, or book an appointment on behalf of a patient without the authority to do so.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Keeping your account secure</h2>
                    <p>
                        Keep your password and any verification codes private. You are responsible for activity that happens under your account. Tell your clinic if you think your account has been accessed without your permission.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Not for emergencies</h2>
                    <p>
                        This system is for booking and managing routine appointments only. It is not monitored around the clock and must not be used for medical emergencies. In an emergency, call your local emergency number or go to your nearest 24-hour facility.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Availability</h2>
                    <p>
                        The system may occasionally be unavailable for maintenance or be temporarily unreachable. It is a booking tool, not a replacement for contacting your clinic directly when something is time-sensitive.
                    </p>
                </article>
            </div>
            <aside class="utility-callout">
                <h2>Updates to these terms</h2>
                <p>
                    These terms may be updated from time to time; continuing to use the system after a change means you accept the update. Questions can be sent through the
                    <a runat="server" href="~/Contact.aspx">Contact page</a>
                    .
                </p>
            </aside>
        </div>
    </section>
</asp:Content>
