// SPDX-FileCopyrightText: Copyright (c) 2026 Randy Northrup
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;

namespace OpenTheWindows.Core.Tests.Robustness;

/// <summary>
/// Damages a valid JSON document in a repeatable way: the same seed always gives the
/// same text, so a failing case can be replayed. Half of the results are damaged as
/// text (usually no longer JSON) and half as a tree (still JSON, but with a value of
/// the wrong kind, a missing member or an extra one).
/// </summary>
internal sealed class DocumentMutator(uint seed)
{
    private const int MaxDamage = 4;
    private const int MaxSpan = 24;
    private const int DeepNesting = 200;

    // JsonNode refuses to write half of a surrogate pair, so the tree carries a marker
    // that becomes the escape sequence in the finished text.
    private const string HalfPairMarker = "half-pair";
    private const string HalfPairEscape = "\\uD800";

    private static readonly string[] Fragments =
    [
        "null", "{", "}", "[", "]", "\"", ",", ":", "\\", "\\u0000", HalfPairEscape, "-1", "1e999", "99999999999999999999",
        "/*", "//", "\"id\":\"x\",", new string('[', DeepNesting),
    ];

    private static readonly string[] Values =
    [
        "null", "true", "-1", "2147483648", "1.5", "1e999", "\"\"", "\" \"", "\"..\\\\..\\\\x\"", "\"\\u0000\"", "\"" + HalfPairMarker + "\"", "[]", "{}", "[null]", "[[]]", "{\"\":null}",
    ];

    // Splitmix32: small, repeatable on every runtime, and not used for anything secret.
    private const uint Increment = 0x9E3779B9;
    private const uint FirstMix = 0x21F0AAAD;
    private const uint SecondMix = 0x735A2D97;

    private uint _state = seed;

    /// <summary>Returns a damaged copy of <paramref name="json"/>.</summary>
    public string Mutate(string json) => Next(2) == 0 ? MutateText(json) : MutateTree(json);

    private string MutateText(string json)
    {
        string text = json;
        for (int left = Next(MaxDamage) + 1; left > 0 && text.Length > 0; left--)
        {
            int start = Next(text.Length);
            int length = Math.Min(Next(MaxSpan) + 1, text.Length - start);
            text = Next(4) switch
            {
                0 => text.Remove(start, length),
                1 => text.Insert(start, text.Substring(start, length)),
                2 => text[..start],
                _ => text.Insert(start, Fragments[Next(Fragments.Length)]),
            };
        }

        return text;
    }

    private string MutateTree(string json)
    {
        JsonNode root = JsonNode.Parse(json)!;
        for (int left = Next(MaxDamage) + 1; left > 0; left--)
        {
            List<JsonNode> containers = [];
            Collect(root, containers);
            Damage(containers[Next(containers.Count)]);
        }

        return root.ToJsonString().Replace(HalfPairMarker, HalfPairEscape, StringComparison.Ordinal);
    }

    private void Damage(JsonNode container)
    {
        var value = JsonNode.Parse(Values[Next(Values.Length)]);
        if (container is JsonArray array)
        {
            if (array.Count > 0 && Next(2) == 0)
            {
                array[Next(array.Count)] = value;
                return;
            }

            array.Add(value);
            return;
        }

        JsonObject members = container.AsObject();
        string[] names = [.. members.Select(m => m.Key)];
        string name = names.Length > 0 ? names[Next(names.Length)] : "extra";
        if (Next(3) == 0)
        {
            members.Remove(name);
            return;
        }

        members[name] = value;
    }

    private static void Collect(JsonNode? node, List<JsonNode> containers)
    {
        if (node is not (JsonObject or JsonArray))
        {
            return;
        }

        containers.Add(node);
        IEnumerable<JsonNode?> children = node is JsonArray array ? array : node.AsObject().Select(m => m.Value);
        foreach (JsonNode? child in children)
        {
            Collect(child, containers);
        }
    }

    private int Next(int limit)
    {
        _state += Increment;
        uint mixed = _state;
        mixed = (mixed ^ (mixed >> 16)) * FirstMix;
        mixed = (mixed ^ (mixed >> 15)) * SecondMix;
        mixed ^= mixed >> 15;
        return (int)(mixed % (uint)limit);
    }
}
