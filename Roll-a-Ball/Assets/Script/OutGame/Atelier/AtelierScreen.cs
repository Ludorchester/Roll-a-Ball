using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roll_a_Ball.OutGame
{
    public abstract class AtelierScreen : ScreenBase
    {
        private static readonly string[] Titles = { "ボール", "軌跡", "相棒", "復帰", "ゴール" };
        private static readonly Color Ink = C("303E28"), Card = C("FFF9EC"), Paper = C("FFF6DD"),
            Mint = C("376838"), Muted = C("585442"), Honey = C("8A491C");
        private AtelierTheme theme;
        private readonly List<ShopItemDefinition> products = new List<ShopItemDefinition>();
        private readonly List<Button> tabs = new List<Button>();
        private readonly List<Button> cards = new List<Button>();
        private ShopItemDefinition chosen;
        private UiInputScope input;
        private RectTransform frame, grid;
        private AtelierPreview preview;
        private TMP_FontAsset font;
        private TMP_Text balance, productName, description, note, heroTag, status;
        private Button action, test, reset;
        private Sprite curve;
        private bool custom, backToShop, busy;
        private int slot;
        private string[] equipped;
        private static Color C(string rgb) => OrbDisplay.Paint(rgb);

        protected void OpenAtelier(bool customize, bool fromShop, string itemId = null)
        {
            custom = customize;
            backToShop = fromShop;
            input = GetComponent<UiInputScope>();
            theme = Resources.Load<AtelierTheme>("Atelier/Theme");
            font = GetComponentInChildren<TMP_Text>(true).font;
            curve = Resources.Load<Sprite>("Atelier/Panel");
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }

            var basePanel = Panel(transform, "Studio", 0, 0, 0, 0, Ink, false);
            basePanel.anchorMin = Vector2.zero;
            basePanel.anchorMax = Vector2.one;
            basePanel.offsetMin = basePanel.offsetMax = Vector2.zero;
            basePanel.GetComponent<Image>().sprite = theme.forest;
            basePanel.GetComponent<Image>().color = Color.white;
            var room = Art(basePanel, theme.room, 0, 0, 0, 0).rectTransform;
            room.anchorMax = Vector2.one;
            room.anchorMin = Vector2.zero;
            room.offsetMin = room.offsetMax = Vector2.zero;
            var shade = Panel(room, "Shade", 0, 0, 0, 0, new Color(.12f, .10f, .032f, .31f), false);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            frame = Rect(basePanel, "Atelier", 0, 0, 1720, 950);
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f, .5f);
            equipped = GameDataManager.ReadOutfit();
            var catalog = Resources.Load<ShopItemCatalog>("ShopItemCatalog");
            products.AddRange(catalog.Items);
            products.Sort((a, b) => a.DisplayOrder.CompareTo(b.DisplayOrder));
            Layout();
            BuildHeader();
            BuildPreview();
            grid = Rect(frame, "Products", 0, 225, 978, 718);
            if (custom)
            {
                grid.anchoredPosition = new Vector2(752, -225);
                ((RectTransform)frame.Find("Display case")).anchoredPosition = new Vector2(0, -145);
                foreach (var tab in tabs)
                {
                    ((RectTransform)tab.transform).anchoredPosition += Vector2.right * 752;
                }
            }
            var target = products.Find(item => item.Id == itemId);
            Switch(target?.Slot ?? 0, target);
            GameDataManager.Changed += RefreshBalance;
            RefreshBalance();
        }

        public override void OnClose()
        {
            GameDataManager.Changed -= RefreshBalance;
            StopAllCoroutines();
        }

        private void Layout()
        {
            var bounds = ((RectTransform)transform).rect;
            frame.localScale = Vector3.one * Mathf.Min(bounds.width / 1940f, bounds.height / 1100f);
        }

        protected void Update()
        {
            if (!frame)
            {
                return;
            }

            Layout();
            if (!busy && input.CanReceiveInput && Input.GetKeyDown(KeyCode.Escape))
            {
                Back();
            }
        }

        private static RectTransform Rect(Transform parent, string id, float x, float y, float w, float h)
        {
            var rt = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private RectTransform Panel(Transform parent, string id, float x, float y, float w, float h, Color color, bool rounded = true)
        {
            var rt = Rect(parent, id, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded && curve)
            {
                image.sprite = curve;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.5f;
            }
            return rt;
        }

        private Image Art(Transform parent, Sprite sprite, float x, float y, float w, float h, float slice = 0)
        {
            var image = Rect(parent, sprite.name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            if (slice > 0)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = slice * 100f / sprite.pixelsPerUnit;
            }
            return image;
        }

        private TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var tmp = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = size * .69f;
            tmp.raycastTarget = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private Button ButtonAt(Transform parent, string id, string caption, float x, float y, float w, float h, Color bg, UnityEngine.Events.UnityAction click)
        {
            var rt = Panel(parent, id, x, y, w, h, bg);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1, .91f, .73f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.77f, .84f, .83f);
            colors.disabledColor = new Color(.72f, .77f, .77f, .91f);
            b.colors = colors;
            if (caption != null)
            {
                bool primary = id == "Action" || id == "Switch";
                var panel = Art(rt, primary ? theme.green : theme.wood, -5, -16, w + 10, h + 32, primary ? 6 : 10);
                b.image.color = Color.clear;
                b.targetGraphic = panel;
                Label(rt, caption, 10, -1, w - 20, h, id == "Action" ? 31 : 27, primary ? Paper : Ink, TextAlignmentOptions.Center);
            }
            b.onClick.AddListener(() =>
            {
                if (busy || !input.CanReceiveInput)
                {
                    return;
                }

                UiSoundPlayer.Play(theme.click);
                UiClickPulse.Play(rt);
                click();
            });
            return b;
        }

        private void BuildHeader()
        {
            Art(frame, theme.green, -18, -24, 560, 156, 4.8f);
            Art(frame, theme.leaf, -24, -7, 132, 113);
            Label(frame, custom ? "カスタマイズ" : "森のショップ", 105, 10, 414, 84, 51, Paper);
            Art(frame, theme.paper, 602, 3, 370, 100, 6);
            Art(frame, theme.diamond, 628, 24, 56, 56);
            balance = Label(frame, "", 682, 22, 248, 60, 35, Ink, TextAlignmentOptions.MidlineRight);
            ButtonAt(frame, "Back", backToShop ? "ショップに戻る" : "ステージ選択へ", 1476, 21, 244, 65, Card, Back);
            if (!backToShop)
            {
                ButtonAt(frame, "Switch", custom ? "ショップを見る" : "カスタマイズへ", 1186, 21, 270, 65, Mint, () =>
            {
                if (custom)
                {
                    GameServices.Screens.Replace<ShopScreen>(chosen.Id);
                }
                else
                {
                    GameServices.Screens.Replace<CustomizationScreen>(CustomizationScreen.ReturnDestination.Shop);
                }
            });
            }

            Art(frame, theme.hanging, -151, 132, 178, 267);
            for (int i = 0; i < Titles.Length; i++)
            {
                int captured = i;
                tabs.Add(ButtonAt(frame, "Tab " + i, Titles[i], i * 197, 145, 184, 59, Card, () => Switch(captured)));
            }
        }

        private void BuildPreview()
        {
            var plate = Rect(frame, "Display case", 1012, 145, 708, 783);
            Art(plate, theme.paper, -17, -17, 742, 817, 3.6f);
            Panel(plate, "Recess", 19, 19, 670, 385, C("754721"));
            var go = new GameObject("Product camera");
            preview = go.AddComponent<AtelierPreview>();
            preview.Open(852, 478);
            var picture = Rect(plate, "Live", 25, 25, 658, 373).gameObject.AddComponent<RawImage>();
            picture.texture = preview.Texture;
            picture.raycastTarget = false;
            var vine = Art(plate, theme.ivy, 739, -41, 218, 218).rectTransform;
            vine.localScale = new Vector3(-1, 1, 1);
            Panel(plate, "Tag", 42, 44, 236, 45, new Color(.07f, .15f, .09f, .81f));
            heroTag = Label(plate, "", 43, 44, 234, 45, 21, Paper, TextAlignmentOptions.Center);
            test = ButtonAt(plate, "Test", "ジャンプ", 486, 319, 176, 58, Paper, () =>
            {
                if (slot <= 2)
                {
                    preview.Jump();
                }
                else
                {
                    preview.Replay();
                }
            });
            productName = Label(plate, "", 40, 420, 633, 55, 43, Ink);
            Panel(plate, "Line", 40, 484, 625, 2, C("D1B67D"), false);
            description = Label(plate, "", 40, 491, 629, 85, 27, Muted);
            note = Label(plate, "", 40, 582, 626, 44, 26, Honey);
            status = Label(plate, "", 40, 624, 626, 37, 21, Mint);
            action = ButtonAt(plate, "Action", "購入する", 35, 680, 638, 76, Honey, Choose);
            if (custom)
            {
                reset = ButtonAt(plate, "Remove", "外す", 35, 680, 174, 76, Paper, () => Equip(null));
                var rt = (RectTransform)action.transform;
                rt.anchoredPosition = new Vector2(225, -680);
                rt.sizeDelta = new Vector2(448, 76);
                action.image.rectTransform.sizeDelta = new Vector2(458, 108);
                action.GetComponentInChildren<TMP_Text>().rectTransform.sizeDelta = new Vector2(428, 76);
            }
        }

        protected void OnDestroy()
        {
            GameDataManager.Changed -= RefreshBalance;
            if (preview)
            {
                Destroy(preview.gameObject);
            }
        }

        private void RefreshBalance() => balance.text = "COIN    " + GameDataManager.Currency.ToString("N0");

        private void Switch(int category, ShopItemDefinition target = null)
        {
            slot = category;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].image.sprite = i == slot ? theme.green : theme.wood;
                tabs[i].image.pixelsPerUnitMultiplier = i == slot ? 1f : 10f / 12f;
                tabs[i].GetComponentInChildren<TMP_Text>().color = i == slot ? Paper : Ink;
            }
            var selection = target ?? products.Find(item => item.Id == equipped[slot]) ??
                products.Find(item => item.Slot == slot && item.Owned) ??
                products.Find(item => item.Slot == slot);
            Rebuild(selection);
        }

        private readonly List<ShopItemDefinition> page = new List<ShopItemDefinition>();
        private void Rebuild(ShopItemDefinition selection)
        {
            foreach (Transform child in grid)
            { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            cards.Clear();
            page.Clear();
            foreach (var item in products)
            {
                if (item.Slot == slot)
                {
                    page.Add(item);
                }
            }

            if (custom)
            {
                page.Sort((a, b) => a.Owned == b.Owned ? a.DisplayOrder.CompareTo(b.DisplayOrder) : b.Owned.CompareTo(a.Owned));
                DrawWardrobe();
                SelectProduct(selection);
                cards[page.IndexOf(selection)].Select();
                return;
            }
            int columns = page.Count > 6 ? 4 : 3;
            float step = 985f / columns;
            float width = step - 16;
            for (int i = 0; i < page.Count; i++)
            {
                var item = page[i];
                var button = ButtonAt(grid, item.Id, null, i % columns * step, (i / columns) * 344, width, 328, Card, () => SelectProduct(item));
                cards.Add(button);
                var rt = button.transform;
                button.image.sprite = theme.keycap;
                button.image.pixelsPerUnitMultiplier = .70f;
                var image = Rect(rt, "Art", (width - 196) / 2, 16, 196, 196).gameObject.AddComponent<Image>();
                image.raycastTarget = false;
                image.sprite = item.Icon;
                image.preserveAspect = true;
                var inset = Rect(rt, "Caption", 5, 212, width - 10, 101);
                Label(inset, item.DisplayName, 10, 6, width - 30, 42, 26, Ink, TextAlignmentOptions.Center);
                if (item.LockReason != null)
                {
                    var lockBg = Panel(rt, "Locked", width - 60, 21, 40, 40, Paper);
                    Art(lockBg, theme.padlock, 3, 2, 34, 34);
                }
                bool wearing = equipped[slot] == item.Id;
                string tag = wearing ? "装備中" : item.Owned ? "所持中" : item.LockReason != null ? "未解放" : item.Price == 0 ? "プレゼント" : "COIN  " + item.Price;
                Label(inset, tag, 6, 52, width - 22, 34, 23, item.Owned ? Mint : Honey, TextAlignmentOptions.Center);
            }
            if (page.Count == 7)
            {
                var progress = Rect(grid, "Collection", 3 * step, 344, width, 328);
                Art(progress, theme.paper, -4, -3, width + 8, 334, 5);
                Art(progress, theme.leaf, 82, 24, 66, 55);
                Label(progress, "コレクション", 0, 85, width, 40, 24, Muted, TextAlignmentOptions.Center);
                Label(progress, products.FindAll(item => item.Owned).Count + " / " + products.Count, 0, 121, width, 70, 43, Mint, TextAlignmentOptions.Center);
                Label(progress, "所持アイテム", 0, 198, width, 38, 21, Muted, TextAlignmentOptions.Center);
            }
            if (page.Count == 3)
            {
                DrawLoadout();
            }

            SelectProduct(selection);
            cards[page.IndexOf(selection)].Select();
        }

        private void DrawWardrobe()
        {
            for (int i = 0; i < page.Count; i++)
            {
                var item = page[i];
                var b = ButtonAt(grid, item.Id, null, i % 2 * 491, i / 2 * 108, 474, 98, Card, () => SelectProduct(item));
                cards.Add(b);
                b.image.sprite = theme.keycap;
                Art(b.transform, item.Icon, 17, 10, 76, 76);
                Label(b.transform, item.DisplayName, 115, 6, 340, 48, 29, Ink);
                Label(b.transform, equipped[slot] == item.Id ? "装備中" : item.Owned ? "所持中" : "試着のみ", 116, 50, 324, 34, 22, item.Owned ? Mint : Honey);
            }
            DrawLoadout();
        }

        private void DrawLoadout()
        {
            var strip = Rect(grid, "Loadout", 0, custom ? 128 : 0, 978, 700);
            if (custom)
            {
                strip.localScale = new Vector3(1, .83f, 1);
            }

            Art(strip, theme.paper, -12, 378, 995, 319, 4);
            Label(strip, "現在の装備", 34, 402, 640, 55, 32, Ink);
            for (int i = 0; i < Titles.Length; i++)
            {
                int category = i;
                var item = products.Find(p => p.Id == equipped[category]);
                var b = ButtonAt(strip, "Equipped " + i, null, 32 + i * 184, 470, 172, 192, C("E2D4AB"), () => Switch(category));
                Label(b.transform, Titles[i], 0, 8, 172, 34, 22, Muted, TextAlignmentOptions.Center);
                if (item != null)
                {
                    Rect(b.transform, "Icon", 35, 45, 102, 102).gameObject.AddComponent<Image>().sprite = item.Icon;
                }
                else
                {
                    Label(b.transform, "+", 0, 45, 172, 102, 44, Mint, TextAlignmentOptions.Center);
                }

                Label(b.transform, item?.DisplayName ?? "未装備", 4, 150, 164, 34, 21, Ink, TextAlignmentOptions.Center);
            }
        }

        private void SelectProduct(ShopItemDefinition item)
        {
            chosen = item;
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].image.color = page[i] == item ? C("FFCA72") : Color.white;
            }

            bool wearing = equipped[slot] == item.Id;
            heroTag.text = (wearing ? "装備中" : "試着中") + "    /    " + Titles[slot];
            productName.text = item.DisplayName;
            description.text = item.Description;
            status.text = "";
            var outfit = (string[])equipped.Clone();
            outfit[slot] = item.Id;
            preview.Show(outfit, slot, C(item.PreviewHue));
            test.GetComponentInChildren<TMP_Text>().text = slot <= 2 ? "ジャンプ" : "もう一度";
            if (reset)
            {
                reset.interactable = !string.IsNullOrEmpty(equipped[slot]);
            }

            string reason = item.LockReason;
            string price = item.Price == 0 ? "プレゼント" : item.Price + " コイン";
            note.text = wearing ? "装備中" : item.Owned ? "所持中" : reason == null ? price : price + "    /    " + reason;
            int missing = item.Price - GameDataManager.Currency;
            action.interactable = !wearing && (item.Owned || custom || (reason == null && missing <= 0));
            action.GetComponentInChildren<TMP_Text>().text = wearing ? "装備中" : item.Owned ? "装備する" :
                custom ? "ショップで見る" : reason != null ? "未解放" : missing > 0 ? "あと " + missing + " コイン" :
                item.Price == 0 ? "受け取る" : "購入する";
        }

        private void Choose()
        {
            if (!action.interactable)
            {
                return;
            }

            if (chosen.Owned)
            {
                Equip(chosen.Id);
            }
            else if (custom)
            {
                GameServices.Screens.Replace<ShopScreen>(chosen.Id);
            }
            else
            {
                StartCoroutine(Purchase(chosen));
            }
        }

        private IEnumerator Purchase(ShopItemDefinition item)
        {
            if (item.Price > 0)
            {
                busy = true;
                var result = GameServices.Screens.ShowDialogAsync<ShopPurchaseDialog, bool>(item);
                while (!result.IsCompleted)
                {
                    yield return null;
                }

                busy = false;
                if (result.IsCanceled || result.IsFaulted || !result.Result)
                {
                    action.Select();
                    yield break;
                }
            }
            if (!GameDataManager.TryPurchaseProduct(item))
            {
                status.text = "購入できませんでした";
                yield break;
            }
            Rebuild(item);
            status.text = item.Price == 0 ? "プレゼントを受け取りました！" : "購入しました！ すぐに装備できます";
            preview.Reward(true);
            action.Select();
        }

        private void Equip(string id)
        {
            var next = (string[])equipped.Clone();
            next[slot] = id;
            if (!GameDataManager.SaveOutfit(next))
            {
                status.text = "装備を保存できませんでした";
                return;
            }
            equipped = GameDataManager.ReadOutfit();
            Rebuild(chosen);
            if (id == null)
            {
                preview.Show(equipped, slot, C(chosen.PreviewHue));
                heroTag.text = "現在の装備";
            }
            status.text = id == null ? Titles[slot] + "を外しました" : chosen.DisplayName + "を装備しました";
            if (id != null)
            {
                preview.Reward(false);
            }
        }

        private void Back()
        {
            if (backToShop)
            {
                GameServices.Screens.Replace<ShopScreen>(chosen.Id);
            }
            else
            {
                GameServices.Screens.Replace<StageSelectScreen>();
            }
        }
    }
}
