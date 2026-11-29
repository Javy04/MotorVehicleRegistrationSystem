using System;
using MotorVehicleRegistrationPortal.InsuranceServiceRef;
using MotorVehicleRegistrationPortal.FitnessServiceRef;

namespace MotorVehicleRegistrationPortal.Services
{
    /// <summary>
    /// Normalized internal result model produced after calling an external SOAP verification service.
    /// </summary>
    public class VerificationResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the check passed and is currently valid.
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Gets or sets the status label returned by the service (e.g., <c>Valid</c>, <c>Expired</c>, or <c>Service Error</c>).
        /// </summary>
        public string StatusLabel { get; set; }

        /// <summary>
        /// Gets or sets the parsed expiration date of the policy or certificate, if available.
        /// </summary>
        public DateTime? ExpiryDate { get; set; }

        /// <summary>
        /// Gets or sets a descriptive message explaining the verification outcome or error.
        /// </summary>
        public string Message { get; set; }
    }

    /// <summary>
    /// Client orchestration layer that invokes the live Insurance and Fitness SOAP web services
    /// and maps their responses into normalized <see cref="VerificationResult"/> objects.
    /// </summary>
    public class VehicleVerificationService
    {
        /// <summary>
        /// Verifies motor vehicle insurance status via <c>InsuranceService.asmx</c>, falling back
        /// to the chassis number if a license plate lookup returns <c>Not Found</c>.
        /// </summary>
        /// <param name="licensePlate">The vehicle license plate registration number.</param>
        /// <param name="chassisNumber">The vehicle chassis number used as a lookup identifier or fallback.</param>
        /// <returns>A <see cref="VerificationResult"/> summarizing insurance validity, expiry date, and status message.</returns>
        public VerificationResult CheckInsuranceStatus(string licensePlate, string chassisNumber)
        {
            string plate = (licensePlate ?? string.Empty).Trim().ToUpperInvariant();
            string chassis = (chassisNumber ?? string.Empty).Trim().ToUpperInvariant();
            string identifier = !string.IsNullOrEmpty(plate) ? plate : chassis;

            try
            {
                using (var client = new InsuranceService())
                {
                    var response = client.VerifyInsurance(identifier);

                    // Fallback to chassis number if plate lookup returned Not Found and chassis is available
                    if (!response.IsValid && response.Status == "Not Found" &&
                        !string.IsNullOrEmpty(plate) && !string.IsNullOrEmpty(chassis))
                    {
                        response = client.VerifyInsurance(chassis);
                    }

                    DateTime parsedExpiry;
                    DateTime? expiryDate = DateTime.TryParse(response.ExpiryDate, out parsedExpiry)
                        ? (DateTime?)parsedExpiry
                        : null;

                    return new VerificationResult
                    {
                        IsValid = response.IsValid,
                        StatusLabel = response.Status,
                        ExpiryDate = expiryDate,
                        Message = response.Message
                    };
                }
            }
            catch (Exception ex)
            {
                return new VerificationResult
                {
                    IsValid = false,
                    StatusLabel = "Service Error",
                    ExpiryDate = null,
                    Message = "Unable to reach the Insurance Verification Service: " + ex.Message
                };
            }
        }

        /// <summary>
        /// Verifies motor vehicle certificate of fitness status via the live <c>FitnessService.asmx</c> web service.
        /// </summary>
        /// <param name="chassisNumber">The vehicle chassis number used to look up fitness certificate status.</param>
        /// <returns>A <see cref="VerificationResult"/> summarizing fitness validity, expiry date, and status message.</returns>
        public VerificationResult CheckFitnessStatus(string chassisNumber)
        {
            string chassis = (chassisNumber ?? string.Empty).Trim().ToUpperInvariant();

            try
            {
                using (var client = new FitnessService())
                {
                    var response = client.VerifyFitness(chassis);

                    DateTime parsedExpiry;
                    DateTime? expiryDate = DateTime.TryParse(response.ExpiryDate, out parsedExpiry)
                        ? (DateTime?)parsedExpiry
                        : null;

                    return new VerificationResult
                    {
                        IsValid = response.IsValid,
                        StatusLabel = response.Status,
                        ExpiryDate = expiryDate,
                        Message = response.Message
                    };
                }
            }
            catch (Exception ex)
            {
                return new VerificationResult
                {
                    IsValid = false,
                    StatusLabel = "Service Error",
                    ExpiryDate = null,
                    Message = "Unable to reach the Fitness Verification Service: " + ex.Message
                };
            }
        }
    }
}