namespace CarLoan.Application.Requests;

public sealed record InputError(string Field, InputErrorKind Kind);
