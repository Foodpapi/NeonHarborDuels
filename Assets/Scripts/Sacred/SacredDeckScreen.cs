using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NeonHarbor;
using NeonHarborDuels.Bootstrap;
using NeonHarborDuels.UI;

namespace NeonHarbor.Sacred
{
    /// <summary>
    /// Sacred deck editor: paged list of the whole codex with owned/deck counts and add/remove buttons.
    /// The deck is stored in <see cref="SaveData"/>, so the RPG and standalone duels share it.
    /// </summary>
    public sealed class SacredDeckScreen : IGameScreen
    {
        const int RowsPerPage = 14;

        readonly GameBootstrapper game;
        readonly Transform root;
        readonly CardCodex codex;
        readonly Text infoText;
        readonly Text messageText;
        readonly List<Text> rowLabels = new List<Text>();
        readonly List<Button> addButtons = new List<Button>();
        readonly List<Button> removeButtons = new List<Button>();
        int page;
        string message = "";

        public SacredDeckScreen(GameBootstrapper game, Transform root)
        {
            this.game = game;
            this.root = root;
            SacredRpg.Boot();
            codex = SacredRpg.Codex ?? CardCodex.Load();

            MakeLabel("Title", "Deck Editor", 48, new Color(0.20f, 0.90f, 1.00f), TextAnchor.MiddleCenter, 0f, -140f, 70f, 900f);
            infoText = MakeLabel("Info", "", 22, new Color(0.80f, 0.85f, 0.95f), TextAnchor.MiddleLeft, -520f, -60f, 70f, 640f);
            messageText = MakeLabel("Message", "", 24, new Color(1.00f, 0.90f, 0.60f), TextAnchor.MiddleCenter, 0f, -470f, 40f, 900f);

            MakeButton("Save", "Save Deck", 240f, 56f, -300f, -440f, () => { SaveData.Current.Save(); message = "Deck saved."; Refresh(); });
            MakeButton("Leave", "Back", 240f, 56f, 300f, -440f, () => game.ShowSacredRpg());
            MakeButton("Prev", "Prev", 140f, 48f, 540f, -440f, () => { page--; Refresh(); });
            MakeButton("Next", "Next", 140f, 48f, 700f, -440f, () => { page++; Refresh(); });

            BuildRows();
            Refresh();
        }

        void BuildRows()
        {
            for (int i = 0; i < RowsPerPage; i++)
            {
                rowLabels.Add(MakeLabel("Row" + i, "", 20, new Color(0.90f, 0.92f, 1.00f), TextAnchor.MiddleLeft, -420f, 170f - i * 46f, 40f, 620f));
                int row = i;
                addButtons.Add(MakeButton("Add" + i, "+", 70f, 40f, 320f, 170f - i * 46f, () => Change(row, true)));
                removeButtons.Add(MakeButton("Remove" + i, "-", 70f, 40f, 420f, 170f - i * 46f, () => Change(row, false)));
            }
        }

        void Change(int row, bool add)
        {
            var all = codex.All;
            int index = page * RowsPerPage + row;
            if (index < 0 || index >= all.Count) return;

            var def = all[index];
            if (add)
            {
                string problem = SacredRpg.AddToDeck(def.id);
                message = problem ?? ("Added " + def.name + ".");
            }
            else
            {
                SacredRpg.RemoveFromDeck(def.id);
                message = "Removed " + def.name + ".";
            }
            Refresh();
        }

        void Refresh()
        {
            var save = SaveData.Current;
            var all = codex.All;
            int pages = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)RowsPerPage));
            page = Mathf.Clamp(page, 0, pages - 1);

            infoText.text = "Main " + SacredRpg.MainCount() + "/60    Extra " + SacredRpg.ExtraCount() + "/15    Money " + save.money
                + "\nPage " + (page + 1) + "/" + pages + "   ·   up to 3 copies each";
            messageText.text = message;

            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = page * RowsPerPage + i;
                if (index >= all.Count)
                {
                    rowLabels[i].text = "";
                    addButtons[i].gameObject.SetActive(false);
                    removeButtons[i].gameObject.SetActive(false);
                    continue;
                }

                var def = all[index];
                int owned = SacredRpg.Owned(def.id);
                int inDeck = SacredRpg.CountInDeck(def.id);
                string kind = def.IsMonster ? (def.IsExtraDeck ? "Extra" : "Main") : (def.IsTrap ? "Trap" : "Spell");
                rowLabels[i].text = def.name + "  ·  " + kind + "  ·  owned " + owned + "  ·  deck " + inDeck;

                addButtons[i].gameObject.SetActive(true);
                addButtons[i].interactable = SacredRpg.CanAdd(def.id);

                removeButtons[i].gameObject.SetActive(true);
                removeButtons[i].interactable = inDeck > 0;
            }
        }

        Text MakeLabel(string name, string text, int size, Color color, TextAnchor align, float x, float y, float h, float w)
        {
            return UIFactory.CreateLabel(root, name, text, size, color, align,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x - w * 0.5f, y - h * 0.5f), new Vector2(x + w * 0.5f, y + h * 0.5f));
        }

        Button MakeButton(string name, string label, float w, float h, float x, float y, Action onClick)
        {
            return UIFactory.CreateButton(root, name, label, new Vector2(w, h), new Vector2(x, y), onClick);
        }

        public void Shutdown() { }
    }
}
