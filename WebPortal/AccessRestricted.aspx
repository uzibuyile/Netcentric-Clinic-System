<%@ Page Title="Access restricted" Language="C#" MasterPageFile="~/MasterPages/Public.Master" AutoEventWireup="true" CodeBehind="AccessRestricted.aspx.cs" Inherits="clinic_management_web.AccessRestrictedPage" %>
<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="page-intro utility-page-intro" aria-labelledby="restricted-heading">
        <div class="container clinic-container">
            <h1 id="restricted-heading">Please open a fresh form.</h1>
            <p>
                Your form session may have expired, or this action is not available for your account. No changes were made by this request.
            </p>
        </div>
    </section>
    <section class="section pt-0">
        <div class="container clinic-container">
            <aside class="utility-callout">
                <h2>Continue securely</h2>
                <p>
                    <a runat="server" href="~/sign-in">Return to sign in</a>
                    and open the page again. If you are already signed in, return to your
                    <a runat="server" href="~/portal">dashboard</a>
                    to find the actions available to you.
                </p>
                <p>
                    If the problem continues,
                    <a runat="server" href="~/Contact.aspx">contact the clinic</a>
                    for assistance.
                </p>
            </aside>
        </div>
    </section>
</asp:Content>
