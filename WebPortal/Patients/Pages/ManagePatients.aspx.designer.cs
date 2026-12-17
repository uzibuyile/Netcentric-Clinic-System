namespace clinic_management_web
{
    public partial class ManagePatients
    {
        protected global::System.Web.UI.WebControls.Panel AccessDeniedPanel;
        protected global::System.Web.UI.WebControls.Panel ContentPanel;
        protected global::System.Web.UI.WebControls.Panel StatusMessage;
        protected global::System.Web.UI.WebControls.ValidationSummary RegisterPatientValidationSummary;
        protected global::System.Web.UI.WebControls.Label FirstNameLabel;
        protected global::System.Web.UI.WebControls.TextBox FirstNameTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator FirstNameRequired;
        protected global::System.Web.UI.WebControls.Label LastNameLabel;
        protected global::System.Web.UI.WebControls.TextBox LastNameTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator LastNameRequired;
        protected global::System.Web.UI.WebControls.Label IdNumberLabel;
        protected global::System.Web.UI.WebControls.TextBox IdNumberTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator IdNumberRequired;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator IdNumberFormatValidator;
        protected global::System.Web.UI.WebControls.Label PhoneLabel;
        protected global::System.Web.UI.WebControls.TextBox PhoneTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator PhoneRequired;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator PhoneFormatValidator;
        protected global::System.Web.UI.WebControls.Label RaceLabel;
        protected global::System.Web.UI.WebControls.DropDownList RaceDropDownList;
        protected global::System.Web.UI.WebControls.Label EmailLabel;
        protected global::System.Web.UI.WebControls.TextBox EmailTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator EmailRequired;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator EmailFormatValidator;
        protected global::System.Web.UI.WebControls.Button RegisterPatientButton;
        protected global::System.Web.UI.WebControls.TextBox SearchTextBox;
        protected global::System.Web.UI.WebControls.Button SearchButton;
        protected global::System.Web.UI.WebControls.GridView PatientsGrid;
        protected global::System.Web.UI.WebControls.Panel EditPatientPanel;
        protected global::System.Web.UI.WebControls.HiddenField SelectedPatientId;
        protected global::System.Web.UI.WebControls.Label EditFirstNameLabel;
        protected global::System.Web.UI.WebControls.TextBox EditFirstNameTextBox;
        protected global::System.Web.UI.WebControls.Label EditLastNameLabel;
        protected global::System.Web.UI.WebControls.TextBox EditLastNameTextBox;
        protected global::System.Web.UI.WebControls.Label EditPhoneLabel;
        protected global::System.Web.UI.WebControls.TextBox EditPhoneTextBox;
        protected global::System.Web.UI.WebControls.Button SavePatientButton;
        protected global::System.Web.UI.WebControls.Button CloseEditPatientButton;
    }
}
