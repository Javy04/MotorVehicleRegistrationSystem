using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Services;

namespace MotorVehicleRegistrationPortal.Services
{
    /// <summary>
    /// Data transfer object representing the SOAP response returned by <see cref="InsuranceService.VerifyInsurance"/>.
    /// </summary>
    public class InsuranceVerificationResponse
    {
        /// <summary>
        /// Gets or sets a value indicating whether the vehicle has an active, unexpired insurance policy.
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Gets or sets the standardized verification status label (e.g., <c>Valid</c>, <c>Expired</c>, <c>Not Found</c>, or <c>Invalid Request</c>).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the motor vehicle insurance policy number, if a record was found.
        /// </summary>
        public string PolicyNumber { get; set; }

        /// <summary>
        /// Gets or sets the name of the insurance provider issuing the policy.
        /// </summary>
        public string ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the coverage tier or type (e.g., Comprehensive or Third-Party).
        /// </summary>
        public string CoverageType { get; set; }

        /// <summary>
        /// Gets or sets the policy expiration date formatted as <c>yyyy-MM-dd</c>.
        /// </summary>
        public string ExpiryDate { get; set; }

        /// <summary>
        /// Gets or sets a human-readable summary message describing the insurance verification outcome.
        /// </summary>
        public string Message { get; set; }
    }

    /// <summary>
    /// ASMX SOAP web service that verifies motor vehicle insurance policy status against
    /// <c>InsurancePolicies</c> by matching either a license plate number or chassis number.
    /// </summary>
    [WebService(Namespace = "http://taj.gov.jm/mvrs/insurance")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class InsuranceService : WebService
    {
        /// <summary>
        /// Looks up the most recent insurance policy matching the provided license plate or chassis number
        /// and evaluates whether its expiry date is on or after the current date.
        /// </summary>
        /// <param name="plateOrChassis">The vehicle license plate registration number or chassis number.</param>
        /// <returns>An <see cref="InsuranceVerificationResponse"/> containing policy status, metadata, and details.</returns>
        [WebMethod(Description = "Verifies motor vehicle insurance policy status using a license plate number or chassis number.")]
        public InsuranceVerificationResponse VerifyInsurance(string plateOrChassis)
        {
            string input = (plateOrChassis ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(input))
            {
                return new InsuranceVerificationResponse
                {
                    IsValid = false,
                    Status = "Invalid Request",
                    Message = "License plate or chassis number is required."
                };
            }

            string connStr = ConfigurationManager.ConnectionStrings["MVRSConnectionString"].ConnectionString;
            const string query = @"
                SELECT TOP 1
                    ip.PolicyNumber,
                    ip.ProviderName,
                    ip.CoverageType,
                    ip.ExpiryDate,
                    ip.Status
                FROM dbo.InsurancePolicies ip
                INNER JOIN dbo.Vehicles v ON ip.VehicleId = v.VehicleId
                WHERE UPPER(v.LicensePlate) = @Identifier
                   OR UPPER(v.ChassisNumber) = @Identifier
                ORDER BY ip.ExpiryDate DESC;";

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Identifier", input);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new InsuranceVerificationResponse
                        {
                            IsValid = false,
                            Status = "Not Found",
                            Message = "No insurance policy record found for the specified vehicle."
                        };
                    }

                    DateTime expiryDate = Convert.ToDateTime(reader["ExpiryDate"]);
                    string policyNumber = reader["PolicyNumber"].ToString();
                    string providerName = reader["ProviderName"].ToString();
                    string coverageType = reader["CoverageType"].ToString();
                    bool isValid = expiryDate.Date >= DateTime.Today;

                    return new InsuranceVerificationResponse
                    {
                        IsValid = isValid,
                        Status = isValid ? "Valid" : "Expired",
                        PolicyNumber = policyNumber,
                        ProviderName = providerName,
                        CoverageType = coverageType,
                        ExpiryDate = expiryDate.ToString("yyyy-MM-dd"),
                        Message = isValid
                            ? $"Active {coverageType} policy ({policyNumber}) with {providerName}, valid through {expiryDate:yyyy-MM-dd}."
                            : $"Insurance policy ({policyNumber}) with {providerName} expired on {expiryDate:yyyy-MM-dd}."
                    };
                }
            }
        }
    }
}