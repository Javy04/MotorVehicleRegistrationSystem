using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.UI;

namespace MotorVehicleRegistrationPortal
{
    /// <summary>
    /// Handles user authentication, session initialization, and sign-out operations for the portal.
    /// </summary>
    public partial class Login : Page
    {
        /// <summary>
        /// Initializes the login view on first page load based on the user's current session state.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">Event arguments for the page load.</param>
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                UpdateViewState();
            }
        }

        /// <summary>
        /// Validates user credentials against the Users table, initializes session variables on success,
        /// and redirects authenticated users to the My Vehicles dashboard.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">Event arguments for the click event.</param>
        protected void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter both your username and password.");
                return;
            }

            ConnectionStringSettings connSetting = ConfigurationManager.ConnectionStrings["MVRSConnectionString"];
            if (connSetting == null || string.IsNullOrWhiteSpace(connSetting.ConnectionString))
            {
                ShowError("Database connection is not configured yet. Please check web.config.");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connSetting.ConnectionString))
                {
                    string sql = @"
                        SELECT UserId, Username, FullName, PasswordHash
                        FROM Users
                        WHERE Username = @Username";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        conn.Open();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedPassword = reader["PasswordHash"].ToString();

                                // Note: Plain-text comparison used for seeded prototype credentials; replace with salted password hashing in production.
                                if (storedPassword == password)
                                {
                                    Session["UserId"] = Convert.ToInt32(reader["UserId"]);
                                    Session["Username"] = reader["Username"].ToString();
                                    Session["FullName"] = reader["FullName"].ToString();

                                    Response.Redirect("~/MyVehicles.aspx", false);
                                    Context.ApplicationInstance.CompleteRequest();
                                    return;
                                }
                            }
                        }
                    }
                }

                ShowError("Invalid username or password.");
            }
            catch (Exception)
            {
                ShowError("Unable to complete sign-in right now. Please try again later.");
            }
        }

        /// <summary>
        /// Clears and abandons the active user session and redirects back to the login page.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">Event arguments for the click event.</param>
        protected void btnSignOut_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Toggles visibility between the login form and the active-user panel depending on session state.
        /// </summary>
        private void UpdateViewState()
        {
            bool isLoggedIn = Session["UserId"] != null;
            phLoginForm.Visible = !isLoggedIn;
            phAlreadyLoggedIn.Visible = isLoggedIn;

            if (isLoggedIn)
            {
                string name = Session["FullName"] != null
                    ? Session["FullName"].ToString()
                    : Session["Username"]?.ToString();
                lblActiveUser.Text = Server.HtmlEncode(name);
            }
        }

        /// <summary>
        /// Displays an HTML-encoded validation or authentication error message on the login form.
        /// </summary>
        /// <param name="message">The error message to display to the user.</param>
        private void ShowError(string message)
        {
            pnlMessage.Visible = true;
            lblMessage.Text = Server.HtmlEncode(message);
        }
    }
}