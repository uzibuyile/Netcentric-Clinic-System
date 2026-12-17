namespace clinic_management_web
{
    public partial class ManageStaffAccounts
    {
        protected global::System.Web.UI.WebControls.Panel AccessDeniedPanel;
        protected global::System.Web.UI.WebControls.Panel ContentPanel;
        protected global::System.Web.UI.WebControls.Panel StatusMessage;
        protected global::System.Web.UI.WebControls.ValidationSummary AddStaffValidationSummary;
        protected global::System.Web.UI.WebControls.Label FirstNameLabel;
        protected global::System.Web.UI.WebControls.TextBox FirstNameTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator FirstNameRequired;
        protected global::System.Web.UI.WebControls.Label LastNameLabel;
        protected global::System.Web.UI.WebControls.TextBox LastNameTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator LastNameRequired;
        protected global::System.Web.UI.WebControls.Label EmailLabel;
        protected global::System.Web.UI.WebControls.TextBox EmailTextBox;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator EmailRequired;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator EmailFormatValidator;
        protected global::System.Web.UI.WebControls.Label PhoneLabel;
        protected global::System.Web.UI.WebControls.TextBox PhoneTextBox;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator PhoneFormatValidator;
        protected global::System.Web.UI.WebControls.Label IdNumberLabel;
        protected global::System.Web.UI.WebControls.TextBox IdNumberTextBox;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator IdNumberFormatValidator;
        protected global::System.Web.UI.WebControls.Label RoleLabel;
        protected global::System.Web.UI.WebControls.DropDownList RoleDropDown;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator RoleRequired;
        protected global::System.Web.UI.WebControls.Panel DoctorFieldsPanel;
        protected global::System.Web.UI.WebControls.Label SpecializationLabel;
        protected global::System.Web.UI.WebControls.TextBox SpecializationTextBox;
        protected global::System.Web.UI.WebControls.Label DoctorShiftLabel;
        protected global::System.Web.UI.WebControls.TextBox DoctorShiftTextBox;
        protected global::System.Web.UI.WebControls.Panel ReceptionistFieldsPanel;
        protected global::System.Web.UI.WebControls.Label ReceptionistShiftLabel;
        protected global::System.Web.UI.WebControls.TextBox ReceptionistShiftTextBox;
        protected global::System.Web.UI.WebControls.Button AddStaffButton;
        protected global::System.Web.UI.WebControls.GridView StaffGrid;
        protected global::System.Web.UI.WebControls.Panel EditStaffPanel;
        protected global::System.Web.UI.WebControls.HiddenField SelectedStaffId;
        protected global::System.Web.UI.WebControls.Label EditFirstNameLabel;
        protected global::System.Web.UI.WebControls.TextBox EditFirstNameTextBox;
        protected global::System.Web.UI.WebControls.Label EditLastNameLabel;
        protected global::System.Web.UI.WebControls.TextBox EditLastNameTextBox;
        protected global::System.Web.UI.WebControls.Label EditPhoneLabel;
        protected global::System.Web.UI.WebControls.TextBox EditPhoneTextBox;
        protected global::System.Web.UI.WebControls.Button SaveStaffButton;
        protected global::System.Web.UI.WebControls.Button CloseEditStaffButton;
    }
}
