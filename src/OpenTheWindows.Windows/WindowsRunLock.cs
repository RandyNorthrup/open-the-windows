// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Runtime.Versioning;
using OpenTheWindows.Core.Abstractions;

namespace OpenTheWindows.Windows;

/// <summary>
/// Machine-wide run lock over a named mutex. The default instance lives in the
/// <c>Global\</c> namespace so the GUI, the CLI and the SYSTEM remediation task all
/// contend for the same lock (creating a <c>Global\</c> object needs
/// <c>SeCreateGlobalPrivilege</c>, which standard users lack, so they cannot squat
/// it). A per-user, unelevated run uses a <c>Local\</c> (session) lock instead. A
/// mutex abandoned by a crashed run is taken over; crash recovery then settles that
/// run's journal.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRunLock : IRunLock
{
    /// <summary>The machine-wide lock name.</summary>
    public const string MachineLockName = @"Global\OpenTheWindows.Run";

    /// <summary>The per-session lock name used by unelevated per-user runs.</summary>
    public const string SessionLockName = @"Local\OpenTheWindows.UserRun";

    private readonly string _name;

    /// <summary>Uses the machine-wide lock.</summary>
    public WindowsRunLock()
        : this(MachineLockName)
    {
    }

    /// <summary>Uses the lock called <paramref name="name"/>.</summary>
    public WindowsRunLock(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _name = name;
    }

    /// <inheritdoc />
    public IDisposable? TryAcquire(TimeSpan timeout)
        => HeldLock.TryEnter(_name, timeout);

    /// <summary>Owns one handle to the entered mutex; releases and closes it on dispose.</summary>
    private sealed class HeldLock : IDisposable
    {
        private readonly Mutex _mutex;
        private bool _disposed;

        private HeldLock(Mutex mutex) => _mutex = mutex;

        /// <summary>Returns the held lock, or null when another run kept it for all of <paramref name="timeout"/>.</summary>
        public static HeldLock? TryEnter(string name, TimeSpan timeout)
        {
            var mutex = new Mutex(initiallyOwned: false, name);
            if (!Enter(mutex, timeout))
            {
                mutex.Dispose();
                return null;
            }

            return new HeldLock(mutex);
        }

        private static bool Enter(Mutex mutex, TimeSpan timeout)
        {
            try
            {
                return mutex.WaitOne(timeout);
            }
            catch (AbandonedMutexException)
            {
                // The previous holder exited without releasing: this thread now owns the mutex.
                return true;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _mutex.ReleaseMutex();
            _mutex.Dispose();
        }
    }
}
