using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BombWorld.Editor
{
    internal static class YardLayout
    {
        static readonly Vector2 TL = new(0,1), TR = new(1,1), BL = new(0,0), C = new(.5f,.5f);
        static readonly Color Ink = Hex("#10292D"), Board = Hex("#19383B"), Edge = Hex("#446263"),
            Ivory = Hex("#FFF2D6"), Muted = Hex("#AFCDC2"), Gold = Hex("#FFCA67");
        static TMP_FontAsset font;
        static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var color); return color; }

        static RectTransform CanvasRoot(YardCatalog catalog)
        {
            font = catalog.lettering;
            var g = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            g.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = g.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return (RectTransform)g.transform;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = TL;
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(w,h);
            return rect;
        }

        static Image Box(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent,name,anchor,x,y,w,h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Text(Transform parent, string value, float x, float y, float w, float h, float size, Color color, bool bold = false)
        {
            var label = Rect(parent,value,TL,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        static Button Button(Transform parent, string title, Vector2 anchor, float x, float y, float w, float h, out TMP_Text label)
        {
            var bg = Box(parent,title,anchor,x,y,w,h,Color.white);
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.normalColor = Gold;
            colors.highlightedColor = Ivory;
            colors.selectedColor = Gold;
            colors.pressedColor = Hex("#E5A549");
            colors.disabledColor = Hex("#839E95");
            button.colors = colors;
            label = Text(bg.transform,title,0,0,w,h,20,Ink,true);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        static Image Band(Transform parent, string name, bool top, float height, Color color)
        {
            var image = Box(parent,name,top ? TL : BL,0, top ? 0 : -height,0,height,color);
            image.rectTransform.anchorMax = top ? TR : new Vector2(1,0);
            return image;
        }

        static void Insignia(Transform parent)
        {
            var mark = Box(parent,"Site mark",TL,28,20,40,40,Gold).transform;
            for (int i = 0; i < 3; i++)
                Box(mark,"Block",TL,7 + i * 9,23 - i * 6,6,11 + i * 6,Ink);
        }

        internal static void Game(YardCatalog catalog)
        {
            var control = new GameObject("Demolition Yard").AddComponent<DemolitionYard>();
            control.catalog = catalog;
            control.view = YardGeometry.Environment(true);
            control.tower = new GameObject("Modular building").transform;
            DemolitionYard.PlaceFloors(catalog, catalog.startingFloors, (prefab,floor,pos,angle) =>
            {
                var part = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, control.tower);
                part.transform.localPosition = pos;
                part.transform.localRotation = Quaternion.Euler(0,angle,0);
                part.name = $"{floor + 1}F {prefab.name}";
            });
            var ui = CanvasRoot(catalog);
            var header = Band(ui,"Site header",true,80,Ink).transform;
            Insignia(header);
            Text(header,"BOMB WORLD",84,12,270,36,30,Ivory,true);
            Text(header,"DEMOLITION DIVISION",85,47,250,20,13,Muted);
            var wallet = Rect(header,"Wallet",TR,-365,14,170,54);
            Text(wallet,"보유 크레딧",0,0,145,18,13,Muted);
            control.walletLabel = Text(wallet,"0  CR",0,17,165,36,25,Gold,true);
            control.shop = Button(header,"장비 상점",TR,-180,17,152,46,out _);

            var tag = Box(ui,"Contract",TL,28,102,232,98,Board).transform;
            Box(tag,"Accent",TL,0,0,5,98,Gold);
            control.siteLabel = Text(tag,"SITE  01 / 08     •     2F",17,11,210,24,14,Muted);
            control.titleLabel = Text(tag,catalog.contracts[0],16,39,210,40,28,Ivory,true);
            var panel = Box(ui,"Building integrity",TR,-260,102,232,76,Board).transform;
            Text(panel,"구조 내구도",15,10,132,32,18,Ivory);
            control.integrityLabel = Text(panel,"100%",142,10,76,32,22,Gold,true);
            var track = Box(panel,"Track",TL,16,52,199,6,Edge);
            control.integrityBar = Box(track.transform,"Remaining",TL,0,0,199,6,Gold);
            // Unity UI requires a sprite for a filled Image to generate the clipped mesh.
            control.integrityBar.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            control.integrityBar.type = Image.Type.Filled;
            control.integrityBar.fillMethod = Image.FillMethod.Horizontal;

            var footer = Band(ui,"Equipment strip",false,93,Ink).transform;
            Text(footer,"장착 장비",28,12,220,21,14,Muted);
            control.toolLabel = Text(footer,catalog.tools[0].title,27,35,300,42,26,Ivory,true);
            Box(footer,"Divider",TL,337,19,1,55,Edge);
            Text(footer,"조준 부위",360,12,230,21,14,Muted);
            control.targetLabel = Text(footer,"부위를 조준하세요",360,37,330,36,21,Gold);
            var guide = Rect(footer,"Controls",TR,-490,12,460,68);
            Text(guide,"좌클릭  타격     /     우클릭 드래그 또는 A · D  회전",0,0,465,30,17,Ivory);
            Text(guide,"주황 기둥을 부수면 위층이 무너집니다.",0,33,465,25,15,Muted);

            var modal = Box(ui,"Contract report",C,-259,-100,518,202,Ink);
            modal.raycastTarget = true;
            Box(modal.transform,"Top rule",TL,0,0,518,5,Gold);
            control.result = modal.gameObject;
            control.resultTitle = Text(modal.transform,"현장 철거 완료",26,20,465,49,34,Ivory,true);
            control.resultDetail = Text(modal.transform,"완료 보너스",27,74,468,39,19,Muted);
            control.next = Button(modal.transform,"다음 건물",TL,27,130,464,48,out control.continueLabel);
            modal.gameObject.SetActive(false);
        }

        internal static void Shop(YardCatalog catalog)
        {
            YardGeometry.Environment(false);
            var depot = new GameObject("Tool Depot").AddComponent<ToolDepot>();
            depot.catalog = catalog;
            var ui = CanvasRoot(catalog);
            var backing = Box(ui,"Depot wall",TL,0,0,0,0,Ink);
            backing.rectTransform.anchorMin = Vector2.zero;
            backing.rectTransform.anchorMax = Vector2.one;
            var board = Rect(ui,"Equipment counter",C,-565,-315,1130,630);
            Text(board,"BOMB WORLD   /   EQUIPMENT DEPOT",0,0,600,25,16,Gold,true);
            Text(board,"장비 상점",0,42,600,78,58,Ivory,true);
            Text(board,"현장에서 회수한 크레딧으로 장비를 구매하고 장착하세요.",2,124,850,34,21,Muted);
            var wallet = Box(board,"Credits",TR,-203,43,203,85,Board).transform;
            Text(wallet,"보유 크레딧",16,8,170,27,15,Muted);
            depot.wallet = Text(wallet,"0  CR",16,34,179,44,29,Gold,true);
            int count = catalog.tools.Length;
            depot.select = new Button[count];
            depot.labels = new TMP_Text[count];
            depot.names = new TMP_Text[count];
            depot.descriptions = new TMP_Text[count];
            depot.stats = new TMP_Text[count];
            float width = (1130 - (count - 1) * 16f) / count;
            for (int i = 0; i < count; i++)
            {
                var tool = catalog.tools[i];
                var card = Box(board,tool.title,TL,i * (width + 16),187,width,314,Board).transform;
                Box(card,"Color strip",TL,0,0,width,5,tool.accent);
                DrawTool(card,i,tool.accent);
                depot.names[i] = Text(card,tool.title,18,106,width-36,42,27,Ivory,true);
                depot.descriptions[i] = Text(card,tool.description,19,154,width-35,27,18,Muted);
                Box(card,"Rule",TL,19,197,width-38,1,Edge);
                depot.stats[i] = Text(card,"장비 사양",19,207,width-38,27,15,Ivory);
                depot.select[i] = Button(card,"장착",TL,18,249,width-36,48,out depot.labels[i]);
            }
            depot.status = Text(board,"장착한 장비는 현장에 즉시 적용됩니다.",2,527,750,55,19,Muted);
            depot.back = Button(board,"현장으로 복귀",TR,-230,530,230,51,out _);
        }

        static void DrawTool(Transform card, int index, Color color)
        {
            var icon = Rect(card,"Tool silhouette",TL,30,55,142,44);
            icon.localRotation = Quaternion.Euler(0,0,12);
            Box(icon,"Handle",TL,0,3,49,13,Muted);
            Box(icon,"Grip",TL,0,1,24,17,Edge);
            Box(icon,"Housing",TL,44,-5,40 + index * 8,29,color);
            Box(icon,"Collar",TL,72 + index * 8,-8,8,35,Ivory);
            if (index == 0) Box(icon,"Bit",TL,80,3,42,11,Muted);
            else if (index == 1)
            {
                Box(icon,"Pulse core",TL,88,-2,35,23,Edge);
                for (int i = 0; i < 3; i++) Box(icon,"Coil",TL,90 + i * 11,-6,5,31,color);
            }
            else Box(icon,"Hammer head",TL,97,-20,32,62,color);
        }
    }
}
