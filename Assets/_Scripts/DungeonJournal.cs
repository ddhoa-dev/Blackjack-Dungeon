using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static BuffView;

// Menu-only reference guide. Never runs item effects or combat hooks.
public sealed class DungeonJournal : MonoBehaviour
{
    [Header("Menu")]
    [SerializeField] private RectTransform helpButton;
    [SerializeField] private GameObject tutorial, heroSelection;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private JournalArt art;
    [Header("Chapters")]
    [SerializeField] private ItemData[] items;
    [SerializeField] private EnemyData[] elites;
    [SerializeField] private BuffData[] buffs;

    private readonly List<ScriptableObject>[] chapters = {
        new List<ScriptableObject>(), new List<ScriptableObject>(), new List<ScriptableObject>(), new List<ScriptableObject>()
    };
    private readonly int[] bookmarks = new int[4];
    private static DungeonJournal active;
    private JournalPages pages;
    private BuffView ui;
    private RectTransform launcher, shade, canvas, spread;
    private GameObject previousFocus;
    private EventSystem events;
    private bool previousNavigation;
    private int chapter;
    private Vector2 lastSize;
    private Transform book;
    private List<ScriptableObject> Entries => chapters[chapter];

    private void Start()
    {
        Register(0,items);
        Register(1,elites);
        Register(2,buffs);
        Register(3,new ScriptableObject[]{Resources.Load<ForgeConfig>("ForgeConfig")});
        canvas = (RectTransform)helpButton.parent;
        ui = new BuffView(font,null);
        Vector2 pos = helpButton.anchoredPosition;
        launcher = Box(canvas,"Dungeon journal",-pos.x,-pos.y,194,200,"#00000000");
        launcher.SetSiblingIndex(helpButton.GetSiblingIndex());
        Button(launcher,Open);
        launcher.gameObject.AddComponent<BuffIconUI>();
        if (art.book)
        {
            Art(launcher,art.book,5,6,166,166,"#10061099");
            Art(launcher,art.book,0,-4,166,166);
        }
        else ui.Label(launcher,"<b>B</b>",0,0,130,130,90,Gold);
        var plaque = Frame(launcher,"Caption",0,87,176,52);
        ui.Label(plaque,"<b>SỔ TAY</b>",0,0,165,48,29,Gold);
    }

    private void Register(int section, ScriptableObject[] source)
    {
        if (source == null) return;
        foreach (var entry in source)
            if (entry && !chapters[section].Contains(entry)) chapters[section].Add(entry);
    }

    private void Build()
    {
        shade = Box(canvas,"Journal backdrop",0,0,0,0,"#100512CD");
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.GetComponent<Image>().raycastTarget = true;
        spread = Rect(shade,"Fit to canvas",0,32,0,0);
        book = Rect(spread,"Dungeon journal",0,0,0,0);
        pages = new JournalPages(book,ui,art,ChangeChapter,Select,Step,Close);
    }

    private void Open()
    {
        if (active || Time.timeScale <= 0 || tutorial.activeInHierarchy || heroSelection.activeInHierarchy) return;
        if (!shade) Build();
        active = this;
        events = EventSystem.current;
        if (events)
        {
            previousFocus = events.currentSelectedGameObject;
            previousNavigation = events.sendNavigationEvents;
            events.SetSelectedGameObject(null);
            events.sendNavigationEvents = false;
        }
        shade.SetAsLastSibling();
        shade.gameObject.SetActive(true);
        Fit();
        ChangeChapter(chapter);
        book.localScale = Vector3.one * .94f;
        book.DOScale(1f,.23f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    private void Fit()
    {
        lastSize = canvas.rect.size;
        spread.localScale = Vector3.one * Mathf.Min(1f,lastSize.x/2160f,lastSize.y/1370f);
    }

    private void Update()
    {
        if (active != this) return;
        if (canvas.rect.size != lastSize) Fit();
        if (Input.GetKeyDown(KeyCode.Tab)) ChangeChapter((chapter+1)%chapters.Length);
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) Step(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow)) Step(1);
    }

    private void ChangeChapter(int section)
    {
        chapter = section;
        pages.ShowChapter(chapter,Entries,bookmarks[chapter]);
    }

    private void Step(int delta)
    {
        if (Entries.Count > 1)
            Select((bookmarks[chapter]+delta+Entries.Count)%Entries.Count);
    }

    private void Select(int index)
    {
        bookmarks[chapter] = index;
        pages.ShowEntry(Entries,index);
    }

    internal static bool CloseIfOpen()
    {
        if (!active) return false;
        active.Close();
        return true;
    }

    private void Close()
    {
        active = null;
        if (book) book.DOKill();
        if (shade) shade.gameObject.SetActive(false);
        if (!events) return;
        events.sendNavigationEvents = previousNavigation;
        if (previousFocus && previousFocus.activeInHierarchy) events.SetSelectedGameObject(previousFocus);
    }

    private void OnDisable()
    {
        if (active == this) Close();
    }

    private void OnDestroy()
    {
        if (launcher) Destroy(launcher.gameObject);
        if (shade) Destroy(shade.gameObject);
    }
}

[Serializable]
public sealed class JournalArt
{
    public Sprite book, ink, paper, leather, frame, close, previous, next;
}
