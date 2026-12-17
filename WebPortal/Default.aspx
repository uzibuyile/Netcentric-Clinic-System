<%@ Page Title="Community healthcare made easier" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="clinic_management_web._Default" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="hero-section" aria-labelledby="home-heading">
        <div class="container clinic-container hero-grid">
            <div class="hero-copy">
                <h1 id="home-heading" class="hero-animate hero-animate-one">
                    Quality healthcare for
                    <strong>our community.</strong>
                </h1>
                <p class="hero-animate hero-animate-two">
                    Access essential clinic information, manage your appointments and stay connected with your local healthcare facility.
                </p>
                <div class="clinic-button-group hero-animate hero-animate-three">
                    <a class="btn btn-clinic-primary" runat="server" href="~/appointments/book">Book an appointment</a>
                    <a class="btn btn-clinic-outline" runat="server" href="~/Services.aspx">Our services</a>
                </div>
            </div>
            <figure class="hero-photo hero-animate hero-photo-animate">
                <img src="<%= ResolveUrl("~/Content/images/clinic-hero.jpg") %>" alt="A clinician speaking with a patient during a consultation." />
            </figure>
        </div>
    </section>
    <section class="service-strip" aria-labelledby="services-heading">
        <div class="container clinic-container">
            <h2 id="services-heading" class="visually-hidden">Patient services</h2>
            <div class="service-strip-grid">
                <article class="service-strip-card">
                    <span class="service-icon" aria-hidden="true">+</span>
                    <h3>Patient care</h3>
                    <p>Find clear information to help you prepare for a routine clinic visit.</p>
                    <a runat="server" href="~/About.aspx">Learn more</a>
                </article>
                <article class="service-strip-card">
                    <span class="service-icon" aria-hidden="true">i</span>
                    <h3>Appointments</h3>
                    <p>Use your patient account to view and request an available appointment.</p>
                    <a runat="server" href="~/sign-in">Sign in to continue</a>
                </article>
                <article class="service-strip-card">
                    <span class="service-icon" aria-hidden="true">✓</span>
                    <h3>Clinic services</h3>
                    <p>Contact the clinic to confirm the service you need before travelling.</p>
                    <a runat="server" href="~/Services.aspx">Explore services</a>
                </article>
            </div>
        </div>
    </section>
    <section class="section appointment-focus-section" aria-labelledby="appointment-focus-heading">
        <div class="container clinic-container appointment-focus-grid">
            <div>
                <h2 id="appointment-focus-heading">Plan a routine visit with confidence.</h2>
                <p>
                    Sign in to your patient account to request an available appointment, review your booking information and keep your next steps in one place.
                </p>
            </div>
            <div class="appointment-focus-actions">
                <a class="btn btn-clinic-primary" runat="server" href="~/sign-in">Sign in to your account</a>
                <small>
                    For non-emergency care only. Call the clinic to confirm service availability.
                </small>
            </div>
        </div>
    </section>
    <section id="how-it-works" class="section" aria-labelledby="process-heading">
        <div class="container clinic-container">
            <div class="section-header">
                <div>
                    <h2 id="process-heading">Getting started takes just a few steps.</h2>
                </div>
            </div>
            <div class="process-grid">
                <article class="process-card">
                    <h3>Create or sign in to your account</h3>
                    <p>Register your patient account or use your existing details to access online appointment options.</p>
                </article>
                <article class="process-card">
                    <h3>Choose a suitable time</h3>
                    <p>Select an available future appointment that matches the service you need.</p>
                </article>
                <article class="process-card">
                    <h3>Receive clear next steps</h3>
                    <p>Review your booking and keep your appointment details available in your patient account.</p>
                </article>
            </div>
        </div>
    </section>
    <section class="section section-alt" aria-labelledby="welcome-heading">
        <div class="container clinic-container welcome-grid">
            <figure class="welcome-photo">
                <img
                    src="<%= ResolveUrl("~/Content/images/clinic-about.jpg") %>"
                    loading="lazy"
                    alt="A clinician speaking with a patient during a consultation."
                    />
            </figure>
            <div class="welcome-copy">
                <h2 id="welcome-heading">Clear information for a community clinic visit.</h2>
                <p>
                    Reservoir Hills Clinic is a public clinic in Durban. Published information describes routine check-ups, medical treatment and health advice. Call ahead if you need help choosing the right service.
                </p>
                <a class="section-link" runat="server" href="~/About.aspx">Learn about the clinic</a>
                <div class="service-list" aria-labelledby="healthcare-services-heading">
                    <h3 id="healthcare-services-heading">Healthcare services offered</h3>
                    <ul>
                        <li>Routine check-ups</li>
                        <li>Medical treatment</li>
                        <li>Health advice</li>
                    </ul>
                    <p>
                        <a runat="server" href="~/Services.aspx">See service information and confirmation guidance</a>
                    </p>
                </div>
            </div>
        </div>
    </section>
    <section class="section" aria-labelledby="visit-heading">
        <div class="container clinic-container">
            <div class="section-header">
                <div>
                    <h2 id="visit-heading">Local care with practical information up front.</h2>
                </div>
            </div>
            <div class="visit-grid">
                <section class="hours-card" aria-labelledby="hours-heading">
                    <h2 id="hours-heading">Clinic hours</h2>
                    <dl>
                        <%= clinic_management_web.MasterPages.PublicMaster.OpeningHoursMarkup(true) %>
                        <div class="hours-row">
                            <dt>Before travelling</dt>
                            <dd>Call to confirm</dd>
                        </div>
                    </dl>
                </section>
                <section class="location-card" aria-labelledby="location-heading">
                    <div>
                        <h2 id="location-heading">Find the right support</h2>
                        <p>For questions about visiting the clinic, opening hours or online support, contact our team before you travel.</p>
                        <p>
                            <a runat="server" href="~/Contact.aspx">View contact and directions information</a>
                        </p>
                    </div>
                    <div class="location-pin" aria-hidden="true">
                        <span>•</span>
                    </div>
                </section>
            </div>
            <section class="final-appointment-cta" aria-labelledby="final-cta-heading">
                <div>
                    <h2 id="final-cta-heading">Manage your appointment without the extra paperwork.</h2>
                </div>
                <a class="btn btn-clinic-outline" runat="server" href="~/Contact.aspx">Contact the clinic</a>
            </section>
        </div>
    </section>
</asp:Content>
