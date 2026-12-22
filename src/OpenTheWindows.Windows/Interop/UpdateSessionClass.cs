// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;

namespace OpenTheWindows.Windows.Interop;

/// <summary>Microsoft.Update.Session coclass (CLSID_UpdateSession).</summary>
[ComImport]
[Guid(Wuapi.SessionClsid)]
internal sealed class UpdateSessionClass;
