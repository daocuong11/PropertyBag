// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using FsCheck.Xunit;

namespace NCode.PropertyBag.Tests;

public class ReadOnlyPropertyBagPropertyTests
{
    // Operations name one of a few keys, so a generated sequence sets, overwrites and removes the same keys often.
    private const int NameCount = 4;

    private static string NameOf(byte name) =>
        (name % NameCount).ToString(CultureInfo.InvariantCulture);

    private static Dictionary<string, string?> Apply(
        PropertyBagDictionary bag,
        Dictionary<string, string?> model,
        (bool Remove, byte Name, string? Value)[] operations
    )
    {
        foreach (var (remove, nameByte, value) in operations)
        {
            var name = NameOf(nameByte);
            var key = new PropertyBagKey<string>(name);
            if (remove)
            {
                bag.Remove(key);
                model.Remove(name);
            }
            else
            {
                bag.SetValue(key, value);
                model[name] = value;
            }
        }

        return model;
    }

    private static bool Matches(IReadOnlyPropertyBag view, Dictionary<string, string?> model)
    {
        for (byte nameByte = 0; nameByte < NameCount; nameByte++)
        {
            var name = NameOf(nameByte);
            var key = new PropertyBagKey<string>(name);
            var found = view.TryGetValue(key, out var actual);
            var expectedFound = model.TryGetValue(name, out var expected);
            if (found != expectedFound || actual != expected)
                return false;
        }

        return true;
    }

    #region TryGetValue Tests

    [Property(Replay = PropertyTestSettings.Seed)]
    public bool TryGetValue_WhenTheBagChangesAfterTheViewIsTaken_TheViewMatchesTheBag(
        (bool Remove, byte Name, string? Value)[] operations
    )
    {
        var bag = new PropertyBagDictionary();
        var view = bag.AsReadOnly();

        var model = Apply(bag, [], operations);

        return Matches(view, model);
    }

    #endregion

    #region Clone Tests

    [Property(Replay = PropertyTestSettings.Seed)]
    public bool Clone_WhenTheBagChangesAfterward_TheCloneKeepsItsEntries(
        (bool Remove, byte Name, string? Value)[] operations,
        (bool Remove, byte Name, string? Value)[] laterOperations
    )
    {
        var bag = new PropertyBagDictionary();
        var view = bag.AsReadOnly();
        var snapshot = Apply(bag, [], operations);

        var clone = view.Clone();
        var laterModel = new Dictionary<string, string?>(snapshot);
        Apply(bag, laterModel, laterOperations);

        return Matches(clone, snapshot);
    }

    #endregion
}
