<%@ Page Title="Privacy policy" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="PrivacyPolicy.aspx.cs" Inherits="clinic_management_web.PrivacyPolicy" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro legal-page-intro" aria-labelledby="privacy-heading">
        <div class="container clinic-container">
            <h1 id="privacy-heading">Privacy policy</h1>
            <p>This policy explains how the patient portal handles information provided through the website.</p>
        </div>
    </section>
    <section class="section pt-0 legal-page">
        <div class="container clinic-container">
            <div class="utility-grid">
                <article class="utility-card">
                    <h2>Information we collect</h2>
                    <p>
                        To register and verify a patient account: name, ID number, cellphone number, date of birth and gender from your ID, optional email/address details, and a password (stored as a one-way hash, never in plain text).
                    </p>
                    <p>
                        For staff accounts: name, email address, and role. Password recovery uses a one-time code sent to a verified cellphone number or email address.
                    </p>
                    <p>For each appointment: the doctor, date, time, and any reason for the visit you choose to provide.</p>
                </article>
                <article class="utility-card">
                    <h2>How it is used</h2>
                    <p>
                        Your details are used to confirm you are who you say you are, send one-time contact verification codes, let you and clinic staff manage your bookings, and let authorised staff coordinate appointments across the clinic.
                    </p>
                    <p>We do not sell your information, and it is not used for advertising.</p>
                </article>
                <article class="utility-card">
                    <h2>Who can see it</h2>
                    <p>
                        Patients can see their own appointment records. Doctors, receptionists, and administrators can see appointment records relevant to their role, as described on the
                        <a runat="server" href="~/About.aspx">About page</a>
                        .
                    </p>
                </article>
                <article class="utility-card">
                    <h2>Your rights</h2>
                    <p>Deleting your account disables sign-in. Your clinic records are retained.</p>
                    <p>
                        You can ask to see, correct, or request deletion of your information by contacting your clinic or its system administrator. Some information, such as appointment history, may need to be kept for record-keeping even after such a request.
                    </p>
                </article>
            </div>
            <aside class="utility-callout">
                <h2>Contact us about privacy</h2>
                <p>
                    If you have questions about how your information is handled, see the
                    <a runat="server" href="~/Contact.aspx">Contact page</a>
                    . This policy may be updated from time to time; significant changes will be reflected here.
                </p>
            </aside>
        </div>
    </section>
</asp:Content>
