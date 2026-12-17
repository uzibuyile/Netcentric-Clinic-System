<%@ Page Title="About our clinic" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="About.aspx.cs" Inherits="clinic_management_web.About" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro" aria-labelledby="about-heading">
        <div class="container clinic-container">
            <h1 id="about-heading">Care that starts by listening.</h1>
            <p>
                Reservoir Hills Clinic is a public clinic in Reservoir Hills, Durban. This site helps make clinic information clearer and easier to plan around real life.
            </p>
        </div>
    </section>
    <section class="section pt-0" aria-labelledby="purpose-heading">
        <div class="container clinic-container about-grid">
            <div class="about-copy">
                <h2 id="purpose-heading">Healthcare that treats people with respect.</h2>
                <p>
                    The published clinic information describes a local medical clinic for routine check-ups, treatment and health advice. We work to make practical visit information and next steps clearer.
                </p>
                <p>
                    The patient portal is one part of that commitment: it gives patients a clearer route to appointment information while helping the clinic plan care responsibly.
                </p>
                <ul class="value-list" aria-label="Our service commitments">
                    <li>
                        <span aria-hidden="true">01</span>
                        <div>
                            <strong>Clear information</strong>
                            <p>We communicate in plain language so patients can make informed choices about their care.</p>
                        </div>
                    </li>
                    <li>
                        <span aria-hidden="true">02</span>
                        <div>
                            <strong>Respectful service</strong>
                            <p>Every patient deserves privacy, dignity and a welcoming experience.</p>
                        </div>
                    </li>
                    <li>
                        <span aria-hidden="true">03</span>
                        <div>
                            <strong>Connected care</strong>
                            <p>We support timely follow-up and referrals where the clinic is not the right place for a patient’s needs.</p>
                        </div>
                    </li>
                </ul>
            </div>
            <div class="about-aside">
                <figure class="about-photo">
                    <img
                        src="<%= ResolveUrl("~/Content/images/clinic-about.jpg") %>"
                        loading="lazy"
                        alt="A clinician talking with a patient during a clinic visit."
                        />
                </figure>
                <aside class="mission-card" aria-labelledby="mission-heading">
                    <h2 id="mission-heading">To make trusted community healthcare easier to reach and easier to understand.</h2>
                    <p>We centre people, not paperwork—whether a patient is visiting in person or using the online portal to plan ahead.</p>
                </aside>
            </div>
        </div>
    </section>
    <section class="section section-alt" aria-labelledby="objectives-heading">
        <div class="container clinic-container">
            <div class="section-header">
                <div>
                    <h2 id="objectives-heading">Practical objectives for better patient journeys.</h2>
                </div>
            </div>
            <div class="objective-grid">
                <article class="objective-card">
                    <h3>Make appointments clearer</h3>
                    <p>Give patients a straightforward way to see available booking options and understand what to do next.</p>
                </article>
                <article class="objective-card">
                    <h3>Support continuity of care</h3>
                    <p>Help the clinic coordinate routine follow-ups and make each visit more useful for the patient.</p>
                </article>
                <article class="objective-card">
                    <h3>Protect patient privacy</h3>
                    <p>Use secure, responsible practices when handling personal information and online account access.</p>
                </article>
            </div>
        </div>
    </section>
    <section class="section" aria-labelledby="care-heading">
        <div class="container clinic-container">
            <div class="section-header">
                <div>
                    <h2 id="care-heading">A clinic service built around the needs of the community.</h2>
                    <p>
                        Use this portal only for non-emergency appointment requests. Please contact the clinic directly when you need help choosing the right service or confirming an existing visit.
                    </p>
                </div>
                <a class="section-link" runat="server" href="~/Services.aspx">Explore services</a>
            </div>
        </div>
    </section>
</asp:Content>
