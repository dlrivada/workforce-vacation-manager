using System;
using System.Linq;
using LanguageExt;
using LanguageExt.Common;
using Microsoft.AspNetCore.Http;
using VacationApi.CQRS.Commands;
using VacationApi.CQRS.Queries;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Mappers;

/// <summary>
/// Pure mapping helpers between commands, domain models, and DTOs.
/// Keeps manual conversions consistent and reusable across the API.
/// </summary>
public static class VacationRequestMappers
{
    public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);

    public static WeekRequest ToWeekRequest(this AllocateWeekCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.StartDay);

    public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day, headers.IdempotencyKey, headers.TraceId, headers.RequestId);

    public static AllocateWeekCommand ToAllocateWeekCommand(this WeekRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.StartDay, headers.TraceId, headers.RequestId);

    public static AllocationHeaders ToAllocationHeaders(this HttpContext context)
    {
        Option<string> Header(string name) =>
            context.Request.Headers.TryGetValue(name, out var values)
                ? Optional(values.FirstOrDefault()).Filter(notEmpty)
                : Option<string>.None;

        static string NewId() => Guid.NewGuid().ToString("N");

        // Extract values from Option
        // IdempotencyKey is optional (can be null)
        var idempotencyKeyOpt = Header("Idempotency-Key");
        var idempotencyKey = idempotencyKeyOpt.IsSome ? (string?)idempotencyKeyOpt.IfNone("") : null;

        var traceId = Header("X-Trace-ID").IfNone(NewId);
        var requestId = Header("X-Request-ID").IfNone(NewId);

        return new AllocationHeaders(idempotencyKey, traceId, requestId);

        static bool notEmpty(string value) => !string.IsNullOrWhiteSpace(value);
    }
}

public static class VacationResponseMappers
{
    public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
        new(result.Status, request.Day, result.SlotId);

    public static WeekResponse ToWeekResponse(this WeekAllocationResult result, WeekRequest request) =>
        new(result.Status, request.StartDay,
            result.Slots?.Select(s => new DaySlotInfo(s.Day, s.SlotId)).ToList());

    public static CleanupResponse ToCleanupResponse(this int deletedCount) =>
        new(deletedCount);
}

public readonly record struct ErrorMapping(int StatusCode, ErrorResponse Payload);

public static class VacationErrorMappers
{
    public static ErrorMapping ToDayErrorMapping(this Error error)
    {
        var message = error.Message ?? "Unexpected error";
        return message switch
        {
            _ when startsWith("INVALID_DATE")
                => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
            _ when startsWith("INVALID_ID")
                => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
            _ when startsWith("RATE_LIMIT_EXCEEDED")
                => new ErrorMapping(429, new ErrorResponse("RATE_LIMIT_EXCEEDED", "Too many requests. Try again later.")),
            _ when startsWith("SERVICE_UNAVAILABLE")
                => new ErrorMapping(503, new ErrorResponse("SERVICE_UNAVAILABLE", "Allocation service is temporarily unavailable.")),
            _
                => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", message))
        };

        bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public static ErrorMapping ToWeekErrorMapping(this Error error)
    {
        var message = error.Message ?? "Unexpected error";
        return message switch
        {
            _ when startsWith("INVALID_DATE")
                => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
            _ when startsWith("INVALID_ID")
                => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
            _ when startsWith("RATE_LIMIT_EXCEEDED")
                => new ErrorMapping(429, new ErrorResponse("RATE_LIMIT_EXCEEDED", "Too many requests. Try again later.")),
            _ when startsWith("SERVICE_UNAVAILABLE")
                => new ErrorMapping(503, new ErrorResponse("SERVICE_UNAVAILABLE", "Allocation service is temporarily unavailable.")),
            _
                => new ErrorMapping(500, new ErrorResponse("WEEK_ALLOCATION_FAILED", message))
        };

        bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}

public static class AdminQueryMappers
{
    public static DayAllocationsResponse ToResponse(this DayAllocationsResult result) =>
        new(result.Day, result.DeptIdHex, result.Count, result.MaxSlots,
            result.Slots.Select(s => new DayAllocationSlotResponse(s.SlotNo, s.EmployeeId, s.Status)).ToList());

    public static DuplicatesResponse ToResponse(this DuplicatesResult result) =>
        new(result.DuplicatesFound,
            result.Duplicates.Select(d => new DuplicateAllocationResponse(d.EmployeeId, d.Day, d.Count)).ToList());

    public static AuditTrailResponse ToResponse(this AuditTrailResult result) =>
        new(result.Count,
            result.Events.Select(e => new AuditEventResponse(e.TraceId, e.RequestId, e.EventType, e.Data, e.CreatedAt)).ToList());

    public static ConstraintsResponse ToResponse(this ConstraintsResult result) =>
        new(result.ViolationsFound,
            result.Violations.Select(v => new ConstraintViolationResponse(v.Day, v.Allocated, v.Max, v.Excess)).ToList());

    public static SystemStatsResponse ToResponse(this SystemStatsResult result) =>
        new(new SlotStatsResponse(result.Slots.Total, result.Slots.Allocated, result.Slots.Available, result.Slots.UtilizationPercent),
            new AuditStatsResponse(result.Audit.TotalEvents));
}
