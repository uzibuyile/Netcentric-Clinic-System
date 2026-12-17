<%@ Page Title="Accessibility" Language="C#" MasterPageFile="~/MasterPages/Public.Master" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="section container">
        <h1>Accessibility</h1>
        <p>
            The clinic website supports keyboard navigation, visible focus indicators, labelled form fields, text validation messages and responsive layouts.
        </p>
        <h2>Using forms</h2>
        <p>
            Use Tab to move between fields and buttons. Required information is marked with an asterisk. Verification codes use six digits. Password visibility can be changed using the eye button.
        </p>
        <h2>Getting assistance</h2>
        <p>
            If you cannot complete an online task, contact reception for assistance or an alternative way to arrange your visit. You can report an accessibility problem through the general enquiry page without including medical or identity information.
        </p>
        <a runat="server" href="~/Contact.aspx">Contact the clinic</a>
    </section>
</asp:Content>
