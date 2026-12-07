using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Upgrade shop UI. Built from code; open it with ShopPanel.Create.
public class ShopPanel : MonoBehaviour
{
    class Row
    {
        public UpgradeType Type;
        public Button Buy;
        public Image[] Pips;
    }

    readonly List<Row> rows = new List<Row>();
    TextMeshProUGUI moneyText;
    System.Action onClose;

    public static ShopPanel Create(Transform canvas, System.Action onClose)
    {
        var overlay = UIKit.Overlay(canvas, "Shop");
        var shop = overlay.gameObject.AddComponent<ShopPanel>();
        shop.onClose = onClose;
        shop.Build(overlay);
        return shop;
    }

    void Build(RectTransform overlay)
    {
        var window = UIKit.Box(overlay, "Window", UIKit.Panel, UIKit.Orange, 8f);
        var w = window.rectTransform;
        w.sizeDelta = new Vector2(1180f, 940f);

        var title = UIKit.Text(w, "Title", "UPGRADE SHOP", 72f, UIKit.Orange);
        Place(title.rectTransform, new Vector2(0f, 380f), new Vector2(1000f, 100f));

        var moneyBox = UIKit.Box(w, "Money", UIKit.Navy, UIKit.PanelLight);
        Place(moneyBox.rectTransform, new Vector2(0f, 295f), new Vector2(320f, 70f));
        moneyText = UIKit.FillText(moneyBox.transform, "", 44f, UIKit.Money);

        var note = UIKit.Text(w, "Note", "Money and upgrades reset every attempt - you can't buy everything, so choose wisely!", 26f, UIKit.Yellow);
        note.fontStyle = FontStyles.Normal;
        Place(note.rectTransform, new Vector2(0f, 222f), new Vector2(1060f, 40f));

        float y = 130f;
        foreach (var def in Upgrades.All)
        {
            rows.Add(BuildRow(w, def, y));
            y -= 130f;
        }

        var close = UIKit.Button(w, "Close", "CLOSE", UIKit.Red, Close, 40f);
        Place((RectTransform)close.transform, new Vector2(0f, -385f), new Vector2(300f, 84f));

        GameData.MoneyChanged += Refresh;
        Refresh();
    }

    Row BuildRow(RectTransform parent, Upgrades.Definition def, float y)
    {
        var bg = UIKit.Box(parent, def.Name, UIKit.PanelLight, UIKit.Navy, 4f);
        Place(bg.rectTransform, new Vector2(0f, y), new Vector2(1060f, 116f));
        var t = bg.transform;

        var name = UIKit.Text(t, "Name", def.Name, 38f, UIKit.TextLight, TextAlignmentOptions.Left);
        Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 20f), new Vector2(460f, 50f));
        var desc = UIKit.Text(t, "Description", def.Description, 26f, UIKit.TextDim, TextAlignmentOptions.Left);
        Anchor(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, -24f), new Vector2(460f, 40f));
        desc.fontStyle = FontStyles.Normal;

        var pips = new Image[def.MaxLevel];
        for (int i = 0; i < def.MaxLevel; i++)
        {
            var pip = UIKit.Image(t, "Pip" + i, UIKit.Locked);
            Anchor(pip.rectTransform, new Vector2(0f, 0.5f), new Vector2(520f + i * 52f, 0f), new Vector2(40f, 40f));
            pips[i] = pip;
        }

        var row = new Row { Type = def.Type, Pips = pips };
        row.Buy = UIKit.Button(t, "Buy", "", UIKit.Green, () => Buy(row), 36f);
        var buyRect = (RectTransform)row.Buy.transform;
        buyRect.anchorMin = buyRect.anchorMax = new Vector2(1f, 0.5f);
        buyRect.pivot = new Vector2(1f, 0.5f);
        buyRect.anchoredPosition = new Vector2(-20f, 0f);
        buyRect.sizeDelta = new Vector2(250f, 84f);
        return row;
    }

    void Buy(Row row)
    {
        if (Upgrades.TryBuy(row.Type))
        {
            Sfx.Buy();
            Refresh();
        }
        else
        {
            Sfx.Click();
        }
    }

    void Refresh()
    {
        if (moneyText == null) return;
        moneyText.text = "$" + GameData.Money;

        foreach (var row in rows)
        {
            int level = Upgrades.LevelOf(row.Type);
            for (int i = 0; i < row.Pips.Length; i++)
                row.Pips[i].color = i < level ? UIKit.Water : UIKit.Locked;

            if (Upgrades.IsMaxed(row.Type))
            {
                UIKit.SetButtonLabel(row.Buy, "MAX");
                UIKit.SetButtonColor(row.Buy, UIKit.Locked);
                row.Buy.interactable = false;
            }
            else
            {
                int cost = Upgrades.NextCost(row.Type);
                bool affordable = GameData.Money >= cost;
                UIKit.SetButtonLabel(row.Buy, "$" + cost);
                UIKit.SetButtonColor(row.Buy, affordable ? UIKit.Green : UIKit.Locked);
                row.Buy.interactable = affordable;
            }
        }
    }

    public void Close()
    {
        Sfx.Click();
        Destroy(gameObject);
        onClose?.Invoke();
    }

    void OnDestroy() => GameData.MoneyChanged -= Refresh;

    static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
