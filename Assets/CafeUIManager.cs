using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public partial class CafeUIManager : MonoBehaviour
{
    [Header("Кнопки")]
    [SerializeField] Button menuButton,shopButton,upgradeButton,financeButton,settingsButton;
    [Header("Игровые окна")]
    [SerializeField] GameObject menuPanel,shopPanel,upgradePanel,financePanel,settingsPanel;

    CafeGame game;
    Button[] nav;
    GameObject[] panels;
    readonly TMP_Text[] hud=new TMP_Text[4];
    readonly Image[] marks=new Image[5];
    int tab;
    bool confirmReset, demo, saveFailed;
    string file;
    float saveTime, toastTime;
    AudioSource audioOut;
    AudioClip tap, success, failure;
    Transform ticket, page;
    Text message;
    RectTransform waitBar,cookBar;
    Text waitLabel, cookLabel;

    void Start()
    {
        Application.targetFrameRate=60;
        demo=Array.IndexOf(Environment.GetCommandLineArgs(),"-cafeDemo")>=0;
        file=Path.Combine(Application.persistentDataPath,demo?"demo.json":"cafe.json");
        game=demo?new CafeGame():CafeSave.Load(file);
        nav=new[]{menuButton,shopButton,upgradeButton,financeButton,settingsButton};
        panels=new[]{menuPanel,shopPanel,upgradePanel,financePanel,settingsPanel};
        InitArt();
        audioOut=gameObject.AddComponent<AudioSource>();
        tap=Tone(420,620,.095f);
        success=Tone(660,990,.32f);
        failure=Tone(320,210,.26f);
        string[] labels={"DayText","MoneyText","ProfitText","RatingText"};
        for(int i=0;i<4;i++) hud[i]=transform.Find("TopBar/"+labels[i]).GetComponent<TMP_Text>();
        InitReviews();
        for(int i=0;i<nav.Length;i++)
        {
            int k=i;
            nav[i].onClick.AddListener(()=>Open(k));
            nav[i].image.sprite=round;
            nav[i].image.type=Image.Type.Sliced;
            marks[i]=Box(nav[i].transform,49,61,152,4,"FFD58E");
        }
        ticket=Area(transform,"Заказ",0,90,1920,880);
        message=Label(transform,"",495,95,930,52,24,Cream,1,true);
        var backing=Box(message.transform,0,0,930,52,"493025");
        backing.transform.SetParent(transform,false);
        backing.transform.SetAsLastSibling();
        SetRect(backing.rectTransform,495,96,930,52);
        message.transform.SetParent(backing.transform,false);
        SetRect(message.rectTransform,0,0,930,52);
        backing.gameObject.SetActive(false);
        Open(game.Closed?3:0);
        if (demo) StartCoroutine(Record());
    }

    void Open(int index)
    {
        if(reviewsPopup) return;
        confirmReset=false;
        tab=index;
        Sound(tap);
        for(int i=0;i<5;i++)
        {
            panels[i].SetActive(i==index);
            marks[i].enabled=i==index;
        }
        Refresh();
    }

    void Refresh()
    {
        hud[0].text="ДЕНЬ  "+game.day;
        hud[1].text="БЮДЖЕТ  "+Money(game.cash);
        hud[2].text="ПРИБЫЛЬ  "+Money(game.Profit);
        hud[3].text="★  "+Stars()+" / 5";
        Clear(ticket);
        if(page!=null) {page.gameObject.SetActive(false);Destroy(page.gameObject);}
        page=Area(panels[tab].transform,"Содержание",0,0,1920,880);
        waitBar=cookBar=null;
        DrawTicket();
        switch(tab)
        {
            case 0: DrawKitchen();break;
            case 1: DrawStore();break;
            case 2: DrawUpgrades();break;
            case 3: DrawFinance();break;
            case 4: DrawSettings();break;
        }
        Progress();
    }

    void Update()
    {
        if (game==null) return;
        if (!demo && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if(reviewsPopup) {CloseReviews();return;}
            Open(tab==4?0:4);
        }
        if(reviewsPopup) return;
        float dt=demo?1f/Fps:Time.unscaledDeltaTime;
        if (toastTime>0 && (toastTime-=dt)<=0) message.transform.parent.gameObject.SetActive(false);
        if (tab!=0 || !Application.isFocused && !demo || game.Closed) return;
        int dish=game.cooking;
        var change=game.Tick(dt);
        if (change==CafeGame.Change.Cooked) Commit(CafeGame.Food[dish]+" · Готово!",success);
        else if (change==CafeGame.Change.Left) AfterGuest("Гость ушёл. Рейтинг снизился",failure);
        else Progress();
        if (game.started && (saveTime+=dt)>5) Save();
    }

    void Progress()
    {
        if (waitBar)
        {
            waitBar.sizeDelta=new Vector2(504*game.patience/game.Wait,10);
            waitLabel.text=reviewsPopup || tab!=0?"Пауза":game.started?"Осталось "+Mathf.CeilToInt(game.patience)+" с":"Таймер начнётся с готовки";
        }
        if (cookBar && game.cooking>=0)
        {
            cookBar.sizeDelta=new Vector2(180*(1-game.remaining/game.Duration),7);
            cookLabel.text="Готовим · "+Mathf.CeilToInt(game.remaining)+" с";
        }
    }

    void Serve()
    {
        int income=game.Price(game.Order);
        if (game.Serve()) AfterGuest("Спасибо!   +"+Money(income),success);
    }

    void AfterGuest(string note,AudioClip clip)
    {
        if (game.Closed) Open(3);
        Commit(note,clip);
    }

    void Commit(string note, AudioClip clip=null)
    {
        Save();
        Refresh();
        Notify(note,clip);
    }

    void Notify(string note, AudioClip clip=null)
    {
        Sound(clip?clip:tap);
        message.text=saveFailed?"Не удалось записать сохранение":note;
        message.transform.parent.gameObject.SetActive(true);
        toastTime=1.65f;
    }

    void Save()
    {
        saveTime=0;
        if(game!=null) saveFailed=!CafeSave.Store(file,game);
    }
    void OnApplicationQuit() => Save();
    void OnApplicationFocus(bool focused) { if(!focused) Save(); }
    void Sound(AudioClip clip) { if(!game.muted) audioOut.PlayOneShot(clip,.38f); }
    static AudioClip Tone(float a,float b,float length)
    {
        const int rate=44100;
        float[] data=new float[(int)(rate*length)];
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate;
            float u=Mathf.Max(0,t-length*.37f);
            data[i]=.42f*(Mathf.Sin(t*a*2*Mathf.PI)*Mathf.Exp(-10*t/length)
                        +Mathf.Sin(u*b*2*Mathf.PI)*Mathf.Exp(-7*u/length));
        }
        var clip=AudioClip.Create("Cafe bell",data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }
}
