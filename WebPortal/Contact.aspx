<%@ Page Title="Contact and directions" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="Contact.aspx.cs" Inherits="clinic_management_web.Contact" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro" aria-labelledby="contact-heading">
        <div class="container clinic-container">
            <h1 id="contact-heading">We’re here to help you plan your visit.</h1>
            <p>
                Contact the clinic for general questions, opening hours and help using the patient portal. Please do not include medical records, prescriptions or emergency details in this form.
            </p>
        </div>
    </section>
    <section class="section pt-0" aria-label="Contact details and enquiry form">
        <div class="container clinic-container contact-layout">
            <div class="contact-details">
                <figure class="contact-photo">
                    <img
                        src="<%= ResolveUrl("~/Content/images/clinic-team.jpg") %>"
                        loading="lazy"
                        alt="Healthcare staff preparing for patient care in a clinic."
                        />
                </figure>
                <section class="contact-info-card" aria-labelledby="visit-us-heading">
                    <h2 id="visit-us-heading">Visit or call</h2>
                    <address>
                        Reservoir Hills Clinic
                        <br />
                        9 Battersea Ave, Reservoir Hills
                        <br />
                        Durban, KwaZulu-Natal, 4091, South Africa
                    </address>
                    <p>
                        <a href="tel:+27312624912">031 262 4912</a>
                    </p>
                    <p>
                        <%= clinic_management_web.MasterPages.PublicMaster.OpeningHoursMarkup(false) %>
                        Please call before travelling to confirm current hours and service availability.
                    </p>
                </section>
                <section class="contact-info-card" aria-labelledby="directions-heading">
                    <h2 id="directions-heading">Directions</h2>
                    <p>
                        The published listing notes wheelchair-accessible parking. Use the contact details above before travelling if you need confirmation of access, services or appointment arrangements.
                    </p>
                    <p>Bring your appointment reference and any clinic documentation you have been asked to bring.</p>
                </section>
                <aside class="contact-info-card contact-info-card-emergency" aria-labelledby="emergency-heading">
                    <h2 id="emergency-heading">Medical emergencies</h2>
                    <p>
                        This contact form is not monitored for emergencies. Seek urgent help from local emergency services or the nearest emergency department instead of waiting for an online response.
                    </p>
                </aside>
            </div>
            <section class="contact-form-card" aria-labelledby="enquiry-heading">
                <h2 id="enquiry-heading">Send a general enquiry</h2>
                <p>We’ll use the details below only to respond to your general clinic or portal question.</p>
                <asp:Panel ID="ContactStatusPanel" runat="server" Visible="false" CssClass="form-status" role="status" aria-live="polite">
                    <asp:Literal ID="ContactStatusLiteral" runat="server" />
                </asp:Panel>
                <p class="required-fields-note"><span aria-hidden="true">*</span> Required fields</p>
                <div class="clinic-form">
                    <asp:HiddenField ID="ContactFormOpenedAt" runat="server" />
                    <div class="honeypot" aria-hidden="true">
                        <asp:Label ID="WebsiteLabel" runat="server" AssociatedControlID="Website">
                            Leave this field empty
                        </asp:Label>
                        <asp:TextBox ID="Website" runat="server" TabIndex="-1" autocomplete="off" />
                    </div>
                    <div class="clinic-form-row">
                        <div class="form-field">
                            <asp:Label ID="FullNameLabel" runat="server" AssociatedControlID="FullName" CssClass="field-label-required">
                                Your name
                            </asp:Label>
                            <asp:TextBox ID="FullName" runat="server" CssClass="clinic-input" MaxLength="120" autocomplete="name" required="required" aria-required="true" data-validation-group="Contact" />
                            <asp:RequiredFieldValidator EnableClientScript="false"
                                ID="FullNameRequired"
                                runat="server"
                                ControlToValidate="FullName"
                                ValidationGroup="Contact"
                                CssClass="validation-message"
                                Display="Dynamic"
                                ErrorMessage="Please enter your name."
                                />
                        </div>
                        <div class="form-field">
                            <asp:Label ID="EmailLabel" runat="server" AssociatedControlID="EmailAddress" CssClass="field-label-required">
                                Email address
                            </asp:Label>
                            <asp:TextBox
                                ID="EmailAddress"
                                runat="server"
                                CssClass="clinic-input"
                                TextMode="Email"
                                MaxLength="256"
                                autocomplete="email"
                                required="required" aria-required="true" data-validation-group="Contact" />
                            <asp:RequiredFieldValidator EnableClientScript="false"
                                ID="EmailRequired"
                                runat="server"
                                ControlToValidate="EmailAddress"
                                ValidationGroup="Contact"
                                CssClass="validation-message"
                                Display="Dynamic"
                                ErrorMessage="Please enter your email address."
                                />
                            <asp:RegularExpressionValidator EnableClientScript="false"
                                ID="EmailFormat"
                                runat="server"
                                ControlToValidate="EmailAddress"
                                ValidationGroup="Contact"
                                CssClass="validation-message"
                                Display="Dynamic"
                                ValidationExpression="^[^\s@]+@[^\s@]+\.[^\s@]+$"
                                ErrorMessage="Enter a valid email address."
                                />
                        </div>
                    </div>
                    <div class="form-field">
                        <asp:Label ID="SubjectLabel" runat="server" AssociatedControlID="Subject" CssClass="field-label-required">
                            Subject
                        </asp:Label>
                        <asp:TextBox ID="Subject" runat="server" CssClass="clinic-input" MaxLength="160" required="required" aria-required="true" data-validation-group="Contact" />
                        <asp:RequiredFieldValidator EnableClientScript="false"
                            ID="SubjectRequired"
                            runat="server"
                            ControlToValidate="Subject"
                            ValidationGroup="Contact"
                            CssClass="validation-message"
                            Display="Dynamic"
                            ErrorMessage="Please add a short subject."
                            />
                    </div>
                    <div class="form-field">
                        <asp:Label ID="MessageLabel" runat="server" AssociatedControlID="Message" CssClass="field-label-required">
                            Your message
                        </asp:Label>
                        <asp:TextBox ID="Message" runat="server" CssClass="clinic-input" TextMode="MultiLine" Rows="6" MaxLength="2000" required="required" aria-required="true" data-validation-group="Contact" />
                        <span class="field-help">
                            For your privacy, do not include diagnoses, prescriptions, ID numbers or other sensitive medical information.
                        </span>
                        <asp:RequiredFieldValidator EnableClientScript="false"
                            ID="MessageRequired"
                            runat="server"
                            ControlToValidate="Message"
                            ValidationGroup="Contact"
                            CssClass="validation-message"
                            Display="Dynamic"
                            ErrorMessage="Please enter your message."
                            />
                    </div>
                    <asp:Button
                        ID="SendEnquiryButton"
                        runat="server"
                        Text="Send enquiry"
                        CssClass="btn btn-clinic-primary"
                        ValidationGroup="Contact"
                        OnClick="SendEnquiryButton_Click"
                        data-validation-group="Contact" />
                </div>
            </section>
        </div>
    </section>
</asp:Content>
