using System;
using System.Globalization;
using System.Web.UI;

namespace clinic_management_web.MasterPages
{
    public partial class PublicMaster : MasterPage
    {
        public static string OpeningHoursMarkup(bool definitionList)
        {
            try
            {
                var context = System.Web.HttpContext.Current;
                var table = context.Items["Public.OpeningHours"] as System.Data.DataTable;
                if (table == null)
                {
                    table = new System.Data.DataTable();
                    using (var c = new System.Data.SqlClient.SqlConnection(clinic_management_web.Data.DatabaseHelper.ConnectionString))
                    using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT IsoWeekday,IsClosed,OpensAt,ClosesAt FROM dbo.OpeningHours ORDER BY IsoWeekday", c))
                    using (var adapter = new System.Data.SqlClient.SqlDataAdapter(cmd))
                        adapter.Fill(table);
                    context.Items["Public.OpeningHours"] = table;
                }

                if (table.Rows.Count != 7)
                    throw new ArgumentException("Opening hours have not been set.");
                var days = new[]
                {
                    "Monday",
                    "Tuesday",
                    "Wednesday",
                    "Thursday",
                    "Friday",
                    "Saturday",
                    "Sunday"
                };
                var output = new System.Text.StringBuilder();
                for (int i = 0; i < table.Rows.Count; i++)
                {
                    var row = table.Rows[i];
                    int first = i;
                    string hours = (bool)row["IsClosed"] ? "Closed" : ((TimeSpan)row["OpensAt"]).ToString(@"hh\:mm") + "–" + ((TimeSpan)row["ClosesAt"]).ToString(@"hh\:mm");
                    while (i + 1 < table.Rows.Count)
                    {
                        var next = table.Rows[i + 1];
                        if (!Equals(row["IsClosed"], next["IsClosed"]) || !Equals(row["OpensAt"], next["OpensAt"]) || !Equals(row["ClosesAt"], next["ClosesAt"]))
                            break;
                        i++;
                    }

                    string label = days[first] + (i > first ? "–" + days[i] : "");
                    if (definitionList)
                        output.Append("<div class=\"hours-row\"><dt>").Append(label).Append("</dt><dd>").Append(hours).Append("</dd></div>");
                    else
                        output.Append("<span>").Append(label).Append(": <strong>").Append(hours).Append("</strong></span><br />");
                }

                return output.ToString();
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "Public.OpeningHours");
                var reason = System.Web.HttpUtility.HtmlEncode(ErrorLogger.GetUserMessage(ex));
                return definitionList ? "<div class=\"hours-row\"><dt>Opening hours</dt><dd>" + reason + "</dd></div>" : reason;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            CurrentYear.Text = DateTime.UtcNow.Year.ToString(CultureInfo.InvariantCulture);
        }
    }
}
