using System;
using System.Collections.Generic;
using System.Linq;
using Game.Controls;
using Game.UI.Settings;
using Xunit;

namespace HudRunner.Tests
{
    public sealed class PcSettingsNavigationTests
    {
        sealed class Item
        {
            public bool Active = true;
            public bool Interactable = true;
            public readonly Item[] Links = new Item[4];
        }

        static bool Available(Item item) => item.Active && item.Interactable;

        static void Wire(Item[][] rows) =>
            PcSettingsNavigation.Wire(rows, Available, (item, left, right, up, down) =>
            {
                item.Links[(int)MenuCommand.Left] = left;
                item.Links[(int)MenuCommand.Right] = right;
                item.Links[(int)MenuCommand.Up] = up;
                item.Links[(int)MenuCommand.Down] = down;
            });

        static Item[][] Rows(params int[] widths) =>
            widths.Select(width => Enumerable.Range(0, width).Select(_ => new Item()).ToArray()).ToArray();

        static MenuCommand Command(string path) => MenuCommandMap.All.Single(binding => binding.Path == path).Command;

        static void AssertReachable(Item[][] rows, Item first, string device)
        {
            var moves = MenuCommandMap.All.Where(binding => binding.Path.StartsWith(device, StringComparison.Ordinal)
                && (int)binding.Command < first.Links.Length).Select(binding => binding.Command).ToArray();
            Assert.Equal(4, moves.Distinct().Count());
            var items = rows.SelectMany(row => row).ToArray();
            foreach (var item in items)
            {
                if (!Available(item)) Assert.All(item.Links, link => Assert.Null(link));
                Assert.All(item.Links.Where(link => link != null), link => Assert.True(Available(link)));
            }

            var seen = new HashSet<Item> { first };
            var queue = new Queue<Item>();
            queue.Enqueue(first);
            while (queue.TryDequeue(out var item))
            {
                foreach (var move in moves)
                {
                    var target = item.Links[(int)move];
                    if (target != null && seen.Add(target)) queue.Enqueue(target);
                }
            }
            Assert.Equal(items.Count(Available), seen.Count);
        }

        [Theory]
        [InlineData("<Keyboard>")]
        [InlineData("<Gamepad>")]
        public void MixedWidthsRemainReachableAsRowsAndButtonsChange(string device)
        {
            var rows = Rows(5, 2, 0, 4, 1, 3);
            var openTab = rows[0][2];
            var apply = rows[5][2];
            Wire(rows);
            AssertReachable(rows, PcSettingsNavigation.Entry(rows, openTab, Available), device);
            Assert.Same(rows[3][3], rows[1][1].Links[(int)MenuCommand.Down]);
            Assert.Null(rows[0][0].Links[(int)MenuCommand.Left]);
            Assert.Null(apply.Links[(int)MenuCommand.Down]);

            foreach (var item in rows[1]) item.Interactable = false;
            Wire(rows);
            Assert.Same(rows[3][0], rows[0][0].Links[(int)MenuCommand.Down]);
            AssertReachable(rows, PcSettingsNavigation.Entry(rows, openTab, Available), device);

            rows[3][1].Active = false;
            apply.Interactable = false;
            Wire(rows);
            Assert.Same(rows[3][2], rows[3][0].Links[(int)MenuCommand.Right]);
            Assert.Same(rows[3][0], rows[3][2].Links[(int)MenuCommand.Left]);
            Assert.Null(rows[5][1].Links[(int)MenuCommand.Right]);
            AssertReachable(rows, PcSettingsNavigation.Entry(rows, openTab, Available), device);

            apply.Interactable = true;
            Wire(rows);
            Assert.Same(apply, rows[5][1].Links[(int)MenuCommand.Right]);
            AssertReachable(rows, PcSettingsNavigation.Entry(rows, openTab, Available), device);
        }

        [Theory]
        [InlineData("<Keyboard>/rightArrow", "<Keyboard>/enter", "<Keyboard>/escape")]
        [InlineData("<Gamepad>/dpad/right", "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast")]
        public void DisplayDialogStartsOnRevertAndReturnsToAvailableEntry(string right, string submit, string back)
        {
            var panel = Rows(5, 2, 1, 3);
            var openTab = panel[0][0];
            var dialog = Rows(2);
            var revert = dialog[0][0];
            var keep = dialog[0][1];
            Wire(dialog);
            Assert.All(revert.Links.Where(link => link != null), link => Assert.Same(keep, link));
            Assert.All(keep.Links.Where(link => link != null), link => Assert.Same(revert, link));
            Assert.Same(keep, revert.Links[(int)Command(right)]);
            Assert.Equal(MenuCommand.Submit, Command(submit));
            Assert.Equal(MenuCommand.Back, Command(back));

            // While the confirmation is open, Apply and the first content row become unavailable.
            panel[3][2].Interactable = false;
            foreach (var item in panel[1]) item.Interactable = false;
            Wire(panel);
            Assert.Same(panel[2][0], PcSettingsNavigation.Entry(panel, openTab, Available));

            panel[2][0].Active = false;
            Wire(panel);
            Assert.Same(openTab, PcSettingsNavigation.Entry(panel, openTab, Available));
        }
    }
}
