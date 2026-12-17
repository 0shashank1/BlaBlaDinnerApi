# Error handling and response format

All error responses produced by the API use [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457). The application replaces ASP.NET Core's default factory with `BlaBlaDinnerProblemDetailsFactory`, registered as a singleton in `Src/BlaBlaDinner.Api/DependencyInjection.cs`.

## Request pipeline

`Src/BlaBlaDinner.Api/Program.cs` configures the middleware in this order:

```text
UseExceptionHandler("/error")
UseHttpsRedirection()
UseAuthentication()
UseAuthorization()
MapControllers()
```

Consequences:

- All unhandled exceptions are re-executed through `ErrorsController.Error()` at `/error` and returned as a **500** problem document.
- All controllers inherit `[ApiController]` and `[Authorize]` from `ApiController`; endpoints that allow anonymous access opt out explicitly with `[AllowAnonymous]`.
- Requests are redirected to HTTPS before authentication.

## How an `ErrorOr` result becomes a response

`ApiController.Problem(List<Error> errors)` in `Src/BlaBlaDinner.Api/Controllers/ApiController.cs` applies these rules:

| Condition | Response |
|---|---|
| Empty error list | `Problem()` → **500** with no description |
| Every error has type `Validation` | `ValidationProblem(...)` → **400** `validationProblemDetails` |
| Any non-validation error | `Problem(errors[0])` → status derived from the **first** error |

Status mapping for the first non-validation error:

| `ErrorType` | HTTP status |
|---|---|
| `Conflict` | 409 |
| `Validation` | 400 |
| `NotFound` | 404 |
| `Unauthorized` | 401 |
| `Failure`, `Unexpected`, or any other | 500 |

Even though `Validation` appears in the switch, a list containing only validation errors never reaches it: it is handled by `ValidationProblem` instead. A mixed list is classified by its first error, so a leading validation error produces 400 while later conflict errors are ignored for status selection.

## `BlaBlaDinnerProblemDetailsFactory`

`Src/BlaBlaDinner.Api/Common/Errors/BlaBlaDinnerProblemDetailsFactory.cs` builds every problem document. For both `CreateProblemDetails` and `CreateValidationProblemDetails` it:

1. Defaults `status` to **500** (`CreateProblemDetails`) or **400** (`CreateValidationProblemDetails`) when not supplied.
2. Fills `title` and `type` from `ApiBehaviorOptions.ClientErrorMapping` when they were not supplied. With `AddControllers()` these are the .NET 10 defaults:

   | Status | `title` | `type` |
   |---|---|---|
   | 400 | Bad Request | `https://tools.ietf.org/html/rfc9110#section-15.5.1` |
   | 401 | Unauthorized | `https://tools.ietf.org/html/rfc9110#section-15.5.2` |
   | 404 | Not Found | `https://tools.ietf.org/html/rfc9110#section-15.5.5` |
   | 409 | Conflict | `https://tools.ietf.org/html/rfc9110#section-15.5.10` |
   | 500 | An error occurred while processing your request. | `https://tools.ietf.org/html/rfc9110#section-15.6.1` |

   When a controller supplies a title (as `Problem(errors[0])` does with `error.Description`), that title wins over the mapped default.
3. Always adds an extension member **`traceId`**, taken from `Activity.Current?.Id` or, as a fallback, `HttpContext.TraceIdentifier`. Use it when reporting an issue.
4. Adds an extension member **`errorCodes`** only when `HttpContext.Items["Errors"]` contains a list of `Error` values. `ApiController.Problem(List<Error>)` sets this item immediately before returning a non-validation problem.
5. Invokes the configured `ProblemDetailsOptions.CustomizeProblemDetails` callback, if one is registered.

### Standard problem shape

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Conflict",
  "status": 409,
  "traceId": "00-9c1f...-01",
  "errorCodes": [
    "IAM.DuplicateEmail"
  ]
}
```

`detail` and `instance` appear only when the controller or MVC supplied them; the domain-error path sets `title` to `error.Description` and leaves both unset.

The `errorCodes` values come from the domain/application `Error.Code` values. Refer to the "Errors" table of each endpoint for the codes that can occur.

### Validation problem shape

When every error is a validation error, `ValidationProblem` converts each `Error` into a model-state entry:

- key = `Error.Code` (for FluentValidation failures this is the **property name**, e.g. `Email`; for domain validation it is the domain code, e.g. `Menu.NameRequired`)
- value = array containing `Error.Description`

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": [
      "'Email' must not be empty."
    ],
    "Password": [
      "'Password' must not be empty."
    ]
  },
  "traceId": "00-9c1f...-01"
}
```

Validation problems do **not** include `errorCodes`, because `ApiController.Problem` does not put those errors in `HttpContext.Items`. Model-binding and `[ApiController]` automatic validation failures take the same `ValidationProblemDetails` path.

## Unhandled exceptions: `/error`

`ErrorsController` is marked `[ApiExplorerSettings(IgnoreApi = true)]`, so it is intentionally absent from Swagger/OpenAPI. It accepts any HTTP method at `/error`:

```csharp
Exception? exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
return Problem(title: exception?.Message ?? "An unexpected error occurred.");
```

The response is a **500** problem document whose `title` is the raw exception message (or the fallback text), plus `type`, `status`, and `traceId`. It has no `errorCodes` extension and no `detail`. Because the title exposes the exception message, clients should treat it as diagnostics rather than a stable, machine-readable value.

## Client guidance

- Branch on `status` first; use `errorCodes[0]` for domain-specific handling of 4xx responses.
- For 400 responses, read field-level messages from `errors` instead of `errorCodes`.
- Log/quote `traceId` when reporting an unexpected failure.
- Authentication failures are modeled in the domain as validation errors (`Auth.InvalidCredentials`), so the login endpoint returns **400** with an `errors` entry rather than 401. A 401 is produced when a protected endpoint is called without a valid bearer token (or with insufficient authorization).

## Design error catalogue vs. the real factory

`blabladinner-domain-model.md` §8.4 sketches a different error shape (`code` field, `422` for validation, `423` for lockout, `403` for suspension) and uses short codes such as `PRICE_CHANGED`. That section is **design guidance only**. The running API — and any endpoint added to it — uses the factory described above, and the domain's actual `Error.Code` values from `Src/BlaBlaDinner.Domain/Common/Errors/`:

| Design code (§8.4) | Actual domain codes | Actual status | Response location |
|---|---|---|---|
| `VALIDATION_FAILED` | FluentValidation property names, `IAM.Required`, `Menu.SectionLimit`, `Booking.SlotOutOfRange`, `Review.DuplicateCriterion`, … | **400** | `errors` dictionary |
| `EMAIL_ALREADY_REGISTERED` | `IAM.DuplicateEmail` | 409 | `errorCodes` |
| `ACCOUNT_LOCKED` | `IAM.AccountLocked` | 409 (**not 423**) | `errorCodes` |
| `ACCOUNT_SUSPENDED` | `IAM.Suspended` | 409 (**not 403**) | `errorCodes` |
| `MENU_NOT_ACTIVATABLE` | `Menu.Invalid` | 400 (**not 422**) | `errors` |
| `DINNER_NOT_PUBLISHABLE` | `Dinner.PublicationIncomplete` | 400 (**not 422**) | `errors` |
| `SOLD_OUT` | `Booking.SoldOut` | 409 | `errorCodes` |
| `BOOKING_CLOSED` / `DINNER_NOT_AVAILABLE` | `Booking.BookingClosed` / `Booking.DinnerNotBookable` | 409 | `errorCodes` |
| `SLOTS_OUT_OF_RANGE` | `Booking.SlotOutOfRange` | 400 | `errors` |
| `ALREADY_BOOKED` | not defined yet | would be 409 | `errorCodes` |
| `CANNOT_BOOK_OWN_DINNER` | `Booking.OwnDinner` | 409 | `errorCodes` |
| `REVIEW_WINDOW_CLOSED` | `Review.WindowClosed` | 409 | `errorCodes` |
| `REVIEW_ALREADY_SUBMITTED` | not defined yet | would be 409 | `errorCodes` |
| `VERSION_CONFLICT` | not defined yet | would be 409 | `errorCodes` |
| `PRICE_CHANGED` | not defined yet | would be 409 | `errorCodes` |

Additional domain codes that have no short design alias but follow the same mapping:

- **409 conflicts:** `IAM.CurrentPasswordIncorrect`, `Menu.DuplicateSection`, `Menu.DuplicateItem`, `Menu.NotOwner`, `Menu.Archived`, `Menu.SnapshotUnavailable`, `Dinner.NotDraft`, `Dinner.NotPublished`, `Dinner.NotClosed`, `Dinner.NotCompletable`, `Dinner.NotOwner`, `Dinner.Terminal`, `Dinner.PriceCurrencyChanged`, all `Booking.State(...)` codes (`Booking.NotRequested`, `Booking.NotConfirmable`, `Booking.NotRejectable`, `Booking.NotPending`, `Booking.DeadlineNotReached`, `Booking.NotConfirmed`, `Booking.Terminal`, `Booking.NotCancellable`, `Booking.Started`, `Booking.NotHost`, `Booking.NotGuest`, …), `Review.SelfNotAllowed`, `Review.NotEditable`, `Review.EditWindowClosed`, `Review.ReplyForbidden`, `Review.ReplyExists`, `Review.NotOwned`, `Review.SlotUnavailable`, `Review.WindowClosed`, `Review.ReviewerMismatch`, `Review.DistributionUnderflow`.
- **404 not found:** `IAM.SessionNotFound`, `Menu.SectionNotFound`, `Menu.ItemNotFound`, `Review.SlotNotFound`.
- **400 validation:** `Auth.InvalidCredentials`, `IAM.Invalid`, `IAM.NewPasswordUnchanged`, `Profile.Required`, `Profile.Invalid`, `Profile.UnknownReliabilityEvent`, `Dinner.Required`, `Dinner.Invalid`, `Booking.Required`, `Booking.Invalid`, `Booking.AttendeesExceedSlots`, `Booking.PrimaryAttendeeRequired`, `Booking.UnknownBookingMode`, `Booking.UnknownCancellationPolicyType`, `Booking.PriceBasisInvalid`, `Booking.ApprovalDeadlineInvalid`, `Booking.CancellationPolicyInvalid`, `Booking.DinnerTimingInvalid`, `Review.Required`, `Review.Invalid`, `Review.DuplicateCriterion`, `Review.UnknownSubjectType`.

Consequences for the designed endpoint pages:

1. Use `status` and `errors`/`errorCodes` to branch — never a top-level `code` field.
2. Treat the design catalogue's `422`/`423`/`403` values as proposals; the factory has no mapping producing 422 or 423, and `403` currently comes only from authorization middleware.
3. Where a designed error has no domain code yet (`PRICE_CHANGED`, `ALREADY_BOOKED`, `REVIEW_ALREADY_SUBMITTED`, `VERSION_CONFLICT`), add a proper `Error` member before implementing the endpoint so it lands in `errorCodes` with the right status.
