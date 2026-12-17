<%@ Page Title="Frequently asked questions" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="FAQ.aspx.cs" Inherits="clinic_management_web.FAQ" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro" aria-labelledby="faq-heading">
        <div class="container clinic-container">
            <h1 id="faq-heading">Common questions, clearly answered.</h1>
            <p>
                Help with registering, signing in and using this patient portal. For care, medication or service questions, please contact the clinic directly.
            </p>
        </div>
    </section>
    <section class="section pt-0">
        <div class="container clinic-container">
            <div class="utility-grid">
                <article class="utility-card">
                    <h2>Who can use this system?</h2>
                    <p>
                        Patients register themselves online. Staff accounts (doctors, receptionists, administrators) are created by a clinic administrator - staff cannot self-register.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>How do I create a patient account?</h2>
                    <p>
                        Choose Create account and enter your name, ID number, cellphone number and password. Email is optional. Verify your cellphone using the code, then sign in.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>How do I book an appointment?</h2>
                    <p>Sign in, choose Book an appointment, select a doctor, date and available time, then confirm your booking.</p>
                </article>
                <article class="utility-card">
                    <h2>Why is a date or time greyed out?</h2>
                    <p>
                        Visits last 60 minutes, with start times every 30 minutes. Booking follows clinic opening hours and doctor availability, up to one year ahead. Sundays are closed; Saturday appointments are available until 13:00. Overlapping visits cannot be booked.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Can I change or cancel a booking?</h2>
                    <p>
                        Open My appointments and choose Reschedule or Cancel on a future appointment that is still Booked. Cancelled appointments remain in your history. Contact reception about a visit that has already started.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Do I need a staff number to sign in?</h2>
                    <p>No. Sign in with your verified cellphone number or verified email address and password.</p>
                </article>
                <article class="utility-card">
                    <h2>I forgot my password. What now?</h2>
                    <p>
                        Choose Reset password on the sign-in page. Enter your verified cellphone number or email address, verify the code and choose a new password.
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Does this system handle emergencies?</h2>
                    <p>
                        No. This is a booking and records system only, with no one monitoring it around the clock. For a medical emergency, call your local emergency number or go to your nearest 24-hour facility - do not wait for an online booking.
                    </p>
                </article>
            </div>
            <aside class="utility-callout">
                <h2>Ask your clinic or our support team</h2>
                <p>
                    For anything about your medical care, prescriptions, or a specific clinic's services and hours, contact that clinic directly. For help with your account or using this website, see the
                    <a runat="server" href="~/Contact.aspx">Contact page</a>
                    .
                </p>
            </aside>
        </div>
    </section>
</asp:Content>
