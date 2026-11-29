using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Services;

namespace MotorVehicleRegistrationPortal.Services
{
    /// <summary>
    /// Data transfer object representing the SOAP response returned by <see cref="FitnessService.VerifyFitness"/>.
    /// </summary>
    public class FitnessVerificationResponse
    {
        /// <summary>
        /// Gets or sets a value indicating whether the vehicle holds a current, unexpired Certificate of Fitness.
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Gets or sets the standardized verification status label (e.g., <c>Valid</c>, <c>Expired</c>, <c>Not Found</c>, or <c>Invalid Request</c>).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the Certificate of Fitness reference number, if a record was found.
        /// </summary>
        public string CertificateNumber { get; set; }

        /// <summary>
        /// Gets or sets the issuing motor vehicle inspection depot name.
        /// </summary>
        public string InspectionDepot { get; set; }

        /// <summary>
        /// Gets or sets the certificate expiration date formatted as <c>yyyy-MM-dd</c>.
        /// </summary>
        public string ExpiryDate { get; set; }

        /// <summary>
        /// Gets or sets a human-readable summary message describing the fitness verification outcome.
        /// </summary>
        public string Message { get; set; }
    }

    /// <summary>
    /// ASMX SOAP web service that validates motor vehicle Certificate of Fitness records
    /// against the <c>FitnessCertificates</c> database table using the vehicle's chassis number.
    /// </summary>
    [WebService(Namespace = "http://taj.gov.jm/mvrs/fitness")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class FitnessService : WebService
    {
        /// <summary>
        /// Looks up the most recent Certificate of Fitness for the specified vehicle chassis number
        /// and evaluates whether its expiry date is on or after the current date.
        /// </summary>
        /// <param name="chassisNumber">The unique manufacturer chassis number of the motor vehicle.</param>
        /// <returns>A <see cref="FitnessVerificationResponse"/> detailing certificate validity, metadata, and status messaging.</returns>
        [WebMethod(Description = "Verifies motor vehicle certificate of fitness status using the vehicle chassis number.")]
        public FitnessVerificationResponse VerifyFitness(string chassisNumber)
        {
            string input = (chassisNumber ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(input))
            {
                return new FitnessVerificationResponse
                {
                    IsValid = false,
                    Status = "Invalid Request",
                    Message = "Vehicle chassis number is required."
                };
            }

            string connStr = ConfigurationManager.ConnectionStrings["MVRSConnectionString"].ConnectionString;
            const string query = @"
                SELECT TOP 1
                    fc.CertificateNumber,
                    fc.InspectionDepot,
                    fc.ExpiryDate,
                    fc.Status
                FROM dbo.FitnessCertificates fc
                INNER JOIN dbo.Vehicles v ON fc.VehicleId = v.VehicleId
                WHERE UPPER(v.ChassisNumber) = @ChassisNumber
                ORDER BY fc.ExpiryDate DESC;";

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ChassisNumber", input);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new FitnessVerificationResponse
                        {
                            IsValid = false,
                            Status = "Not Found",
                            Message = "No Certificate of Fitness record found for the specified chassis number."
                        };
                    }

                    DateTime expiryDate = Convert.ToDateTime(reader["ExpiryDate"]);
                    string certNumber = reader["CertificateNumber"].ToString();
                    string depot = reader["InspectionDepot"].ToString();
                    bool isValid = expiryDate.Date >= DateTime.Today;

                    return new FitnessVerificationResponse
                    {
                        IsValid = isValid,
                        Status = isValid ? "Valid" : "Expired",
                        CertificateNumber = certNumber,
                        InspectionDepot = depot,
                        ExpiryDate = expiryDate.ToString("yyyy-MM-dd"),
                        Message = isValid
                            ? $"Valid Certificate of Fitness ({certNumber}) issued by {depot}, valid through {expiryDate:yyyy-MM-dd}."
                            : $"Certificate of Fitness ({certNumber}) expired on {expiryDate:yyyy-MM-dd}."
                    };
                }
            }
        }
    }
}