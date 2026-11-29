using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace MotorVehicleRegistrationPortal
{
    /// <summary>
    /// Displays all motor vehicles currently linked to the authenticated user's profile
    /// and provides navigation to link additional vehicles or initiate registration renewals.
    /// </summary>
    public partial class MyVehicles : Page
    {
        /// <summary>
        /// Verifies that the user is authenticated, populates the user greeting,
        /// and binds the linked vehicles GridView on initial page load.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">Event arguments for the page load.</param>
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                string displayName = Session["FullName"] != null
                    ? Session["FullName"].ToString()
                    : (Session["Username"] != null ? Session["Username"].ToString() : "User");
                lblUserGreeting.Text = Server.HtmlEncode(displayName);

                LoadLinkedVehicles();
            }
        }

        /// <summary>
        /// Clears and abandons the active user session and redirects to the login page.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">Event arguments for the click event.</param>
        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Queries the UserVehicles and Vehicles tables for all vehicles associated with
        /// the current user's UserId and binds the results to the GridView.
        /// </summary>
        private void LoadLinkedVehicles()
        {
            ConnectionStringSettings connSetting = ConfigurationManager.ConnectionStrings["MVRSConnectionString"];
            if (connSetting == null || string.IsNullOrWhiteSpace(connSetting.ConnectionString))
            {
                ShowMessage("Database connection is not configured. Please check web.config.", isError: true);
                return;
            }

            int userId = Convert.ToInt32(Session["UserId"]);

            try
            {
                using (SqlConnection conn = new SqlConnection(connSetting.ConnectionString))
                {
                    string sql = @"
                        SELECT v.VehicleId,
                               v.LicensePlate,
                               v.ChassisNumber,
                               v.Make,
                               v.Model,
                               v.ModelYear,
                               v.RegistrationExpiryDate,
                               uv.LinkedDate
                        FROM dbo.UserVehicles uv
                        INNER JOIN dbo.Vehicles v ON uv.VehicleId = v.VehicleId
                        WHERE uv.UserId = @UserId
                        ORDER BY v.LicensePlate";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            gvVehicles.DataSource = dt;
                            gvVehicles.DataBind();
                        }
                    }
                }
            }
            catch (Exception)
            {
                ShowMessage("Unable to load your linked vehicles right now. Please try again later.", isError: true);
            }
        }

        /// <summary>
        /// Displays a styled, HTML-encoded status or error banner at the top of the dashboard.
        /// </summary>
        /// <param name="message">The status message text to display.</param>
        /// <param name="isError">True to apply error styling (alert-danger); false for success styling (alert-success).</param>
        private void ShowMessage(string message, bool isError)
        {
            pnlStatus.Visible = true;
            pnlStatus.CssClass = isError ? "alert alert-danger mb-4" : "alert alert-success mb-4";
            lblStatus.Text = Server.HtmlEncode(message);
        }
    }
}