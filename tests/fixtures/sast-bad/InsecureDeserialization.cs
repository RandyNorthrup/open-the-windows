// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

// Vulnerable on purpose and part of no project: the sast gate must report this file,
// or semgrep has stopped working and a clean result means nothing.
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

public class InsecureDeserialization
{
    public object Read(Stream stream)
    {
        BinaryFormatter formatter = new BinaryFormatter();
        return formatter.Deserialize(stream);
    }
}
