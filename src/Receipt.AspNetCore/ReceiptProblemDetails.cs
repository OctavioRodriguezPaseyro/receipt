using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Receipt.AspNetCore;

public static class ReceiptProblemDetails
{
    public static IResult KeyRequired()
    {
        return Results.Problem(
            new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Idempotency key is required.",
                Detail = "The request is missing the required idempotency key header.",
                Extensions = new Dictionary<string, object?>
                {
                    ["code"] = ReceiptErrors.KeyRequired,
                },
            }
        );
    }

    public static IResult FingerprintMismatch()
    {
        return Results.Problem(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Idempotency key was reused with a different request.",
                Detail =
                    "The request fingerprint does not match the original request for this idempotency key.",
                Extensions = new Dictionary<string, object?>
                {
                    ["code"] = ReceiptErrors.FingerprintMismatch,
                },
            }
        );
    }

    public static IResult OperationInProgress()
    {
        return Results.Problem(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Operation is still in progress.",
                Detail = "A previous request with this idempotency key is still being processed.",
                Extensions = new Dictionary<string, object?>
                {
                    ["code"] = ReceiptErrors.OperationInProgress,
                },
            }
        );
    }
}
