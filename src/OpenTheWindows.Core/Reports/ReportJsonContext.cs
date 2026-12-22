// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Text.Json.Serialization;

namespace OpenTheWindows.Core.Reports;

/// <summary>
/// Source-generated serialization for the JSON report document, so the report
/// writers use no reflection-based serialization (trim/AOT safe).
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = false)]
[JsonSerializable(typeof(ReportDocument))]
internal sealed partial class ReportJsonContext : JsonSerializerContext;
