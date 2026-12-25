using System;
using UnityEngine;
using UnityEngine.UI;

public partial class CafeUIManager
{
    const string Ink="493025", Cream="FFF1D6", Paper="FFF6E4", Green="346456", Rust="9B492B", Gold="E5BB7D", Muted="795949";
    readonly Sprite[] sprites=new Sprite[9];
    Font[] faces;
    Sprite round;
    static Color C(string code) {ColorUtility.TryParseHtmlString("#"+code,out var c);return c;}
    static string Money(int n) => n.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture).Replace(","," ")+" ₽";
    string Stars() => (game.rating/10)+","+(game.rating%10);

    void InitArt()
    {
        faces=new[]{Resources.Load<Font>("DejaVuSans"),Resources.Load<Font>("DejaVuSans-Bold"),Resources.Load<Font>("DejaVuSerif-Bold")};
        var atlas=Resources.Load<Texture2D>("CafeAtlas");
        for(int i=0;i<9;i++)
        {
            // Сетка 3 × 3. Поля отделяют соседние изображения при уменьшении.
            int cell=atlas.width/3, margin=16;
            int x=i%3*cell+margin, y=(2-i/3)*cell+margin;
            sprites[i]=Sprite.Create(atlas,new Rect(x,y,cell-2*margin,cell-2*margin),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        var shape=new Texture2D(64,64,TextureFormat.RGBA32,false);
        shape.wrapMode=TextureWrapMode.Clamp;
        for(int x=0;x<64;x++) for(int y=0;y<64;y++)
        {
            var v=new Vector2(Mathf.Max(0,Mathf.Abs(x-31.5f)-10),Mathf.Max(0,Mathf.Abs(y-31.5f)-10));
            shape.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(22-v.magnitude)));
        }
        shape.Apply();
        round=Sprite.Create(shape,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(23,23,23,23));
    }

    static void Clear(Transform parent)
    {
        foreach(Transform t in parent) { t.gameObject.SetActive(false);Destroy(t.gameObject); }
    }

    static void SetRect(RectTransform r,float x,float y,float w,float h)
    {
        r.pivot=r.anchorMin=r.anchorMax=Vector2.up;
        r.anchoredPosition=new Vector2(x,-y);
        r.sizeDelta=new Vector2(w,h);
    }

    static RectTransform Area(Transform parent,string title,float x,float y,float w,float h)
    {
        var t=(RectTransform)new GameObject(title,typeof(RectTransform)).transform;
        t.SetParent(parent,false);
        SetRect(t,x,y,w,h);
        return t;
    }

    Image Box(Transform root,float x,float y,float w,float h,string color)
    {
        var img=Area(root,"Фон",x,y,w,h).gameObject.AddComponent<Image>();
        img.sprite=round;
        img.type=Image.Type.Sliced;
        img.raycastTarget=false;
        img.color=C(color);
        return img;
    }

    void Art(Transform root,int i,float x,float y,float size)
    {
        var img=Area(root,"Рисунок",x,y,size,size).gameObject.AddComponent<Image>();
        img.sprite=sprites[i];
        img.preserveAspect=true;
        img.raycastTarget=false;
    }

    Text Label(Transform root,string s,float x,float y,float w,float h,int size=24,string color=Ink,int font=0,bool center=false)
    {
        var t=Area(root,"Надпись",x,y,w,h).gameObject.AddComponent<Text>();
        t.font=faces[font];
        t.fontSize=size;
        t.color=C(color);
        t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        t.raycastTarget=false;
        t.text=s;
        return t;
    }

    Button Action(Transform root,string id,string title,float x,float y,float w,float h,Action call,string color=Green,bool enabled=true,int size=23)
    {
        var img=Box(root,x,y,w,h,"FFFFFF");
        img.name=id;
        var btn=img.gameObject.AddComponent<Button>();
        btn.targetGraphic=img;
        var c=ColorBlock.defaultColorBlock;
        c.normalColor=c.selectedColor=C(color);
        c.highlightedColor=Color.Lerp(C(color),Color.white,.13f);
        c.pressedColor=Color.Lerp(C(color),Color.black,.2f);
        c.disabledColor=C("EAD9BA");
        btn.colors=c;
        btn.interactable=enabled;
        btn.onClick.AddListener(()=>call());
        img.raycastTarget=true;
        Label(img.transform,title,3,0,w-6,h,size,enabled?Cream:Muted,1,true);
        return btn;
    }

    Transform PaperBox(Transform parent,float x,float y,float w,float h)
    {
        Box(parent,x+4,y+11,w,h,"30180D63");
        Box(parent,x-4,y-4,w+8,h+8,Ink);
        Box(parent,x,y,w,h,Gold);
        return Box(parent,x+4,y+4,w-8,h-8,Paper).transform;
    }

    Transform Sheet(string title,string tag)
    {
        var p=PaperBox(page,938,66,904,752);
        Label(p,title,43,22,805,72,41,Ink,2);
        Label(p,tag,45,95,810,40,22,Muted);
        Box(p,44,149,808,3,"D4AD78");
        return p;
    }

    void DrawTicket()
    {
        int person=game.Closed?0:game.Person;
        Art(ticket,person,188,30,440);
        var p=PaperBox(ticket,118,468,580,344);
        if(game.Closed)
        {
            Label(p,"Смена завершена",15,23,540,65,35,Ink,2,true);
            Label(p,"Обслужено гостей   "+game.served+" из 6",15,99,540,48,27,Green,1,true);
            Label(p,"Прибыль за день   "+Money(game.Profit),15,155,540,50,24,Muted,0,true);
            Action(p,"NewDay","Начать день "+(game.day+1),42,232,488,76,()=>{
                if(game.NextDay()){Open(0);Commit("Кафе открыто!",success);}
            });
            return;
        }
        Label(p,CafeGame.Names[person],34,16,285,58,38,Ink,2);
        Label(p,"ГОСТЬ   "+(game.Guest+1)+" / 6",354,24,205,40,21,Rust,1,true);
        Label(p,CafeGame.Food[game.Order]+"   ·   "+Money(game.Price(game.Order)),34,79,517,53,28,Ink,1);
        waitLabel=Label(p,"",34,137,510,37,21,Muted);
        Box(p,34,182,504,10,"E8D4AF");
        waitBar=Box(p,34,182,504,10,Green).rectTransform;
        bool ready=game.ready[game.Order]>0;
        Action(p,"Serve",ready?"Выдать заказ":"Ожидает",34,220,326,78,Serve,Green,ready);
        Action(p,"Skip","Отказать",372,220,166,78,()=>{game.Miss();AfterGuest("Заказ отменён. Рейтинг снизился",failure);},Rust,true,21);
    }

    void DrawKitchen()
    {
        var p=Sheet("Меню кафе","Выберите блюдо, затем выдайте готовый заказ гостю.");
        for(int i=0;i<3;i++)
        {
            int d=i, y=174+i*181;
            bool wanted=!game.Closed && d==game.Order;
            var row=Box(p,32,y,832,166,wanted?"F6E2BA":"F8EDD7").transform;
            int size=d==2?112:134;
            Art(row,d+6,85-size/2,83-size/2,size);
            Label(row,CafeGame.Food[d],175,14,438,47,28,Ink,1);
            int a=CafeGame.Recipes[d,0], b=CafeGame.Recipes[d,1];
            string recipe=string.Join(" + ",CafeGame.Goods[a]+" ("+game.stock[a]+")",CafeGame.Goods[b].ToLower()+" ("+game.stock[b]+")");
            Label(row,recipe,176,58,446,50,20,Muted);
            Label(row,Money(game.Price(d))+"   ·   Готово   "+game.ready[d],176,107,427,43,22,Green,1);
            bool busy=game.cooking>=0, missing=game.stock[a]==0 || game.stock[b]==0;
            string title=game.Closed?"Закрыто":busy?"Занято":game.ready[d]>=9?"Лимит":missing?"Купить":"Готовить";
            Action(row,"Cook"+d,title,614,57,195,66,()=>{
                if(missing) Open(1);
                else if(game.Cook(d)) {Save();Sound(tap);Refresh();}
            },missing?Rust:Green,!busy && !game.Closed && game.ready[d]<9,22);
            if(game.cooking==d)
            {
                cookBar=Box(row,621,136,180,7,Green).rectTransform;
                cookLabel=row.Find("Cook"+d).GetComponentInChildren<Text>();
                cookLabel.fontSize=19;
            }
            if(wanted) Label(row,"ЗАКАЗ",616,9,193,43,18,Rust,1,true);
        }
    }

    void DrawStore()
    {
        var p=Sheet("Закупки","Одна порция каждого ингредиента на блюдо. На складе до 99.");
        for(int i=0;i<5;i++)
        {
            int k=i, y=177+i*107;
            var row=Box(p,34,y,828,92,"F5E7CE").transform;
            Label(row,CafeGame.Goods[k],21,4,308,46,24,Ink,1);
            Label(row,Money(CafeGame.Costs[k])+" за порцию",22,46,301,37,20,Muted);
            Label(row,"Запас  "+game.stock[k],320,13,170,65,21,Green,1);
            foreach(int n in new[]{1,5})
            {
                int cost=CafeGame.Costs[k]*n;
                Action(row,"Buy"+k+"x"+n,"+"+n+"   "+Money(cost),n==1?476:651,16,162,60,()=>{
                    if(game.Buy(k,n)) Commit(CafeGame.Goods[k]+"  +"+n+"     −"+Money(cost),success);
                },n==1?Green:Rust,!game.Closed && game.cash>=cost && game.stock[k]+n<=99,19);
            }
        }
    }

    void DrawUpgrades()
    {
        string[] desc={"Готовка за 1,5 секунды вместо 3.","Гости готовы ждать ещё 20 секунд.","Каждый заказ приносит ещё 40 ₽."};
        var p=Sheet("Улучшения","Каждое улучшение покупается один раз и действует постоянно.");
        for(int i=0;i<3;i++)
        {
            int k=i;
            var row=Box(p,32,179+i*179,832,155,"F5E7CE").transform;
            Label(row,CafeGame.Upgrades[k],26,25,520,50,29,Ink,1);
            Label(row,desc[k],26,77,521,54,22,Muted);
            Action(row,"Upgrade"+k,game.unlocked[k]?"Куплено":Money(CafeGame.Fees[k]),579,42,227,71,()=>{
                if(game.Upgrade(k)) Commit(CafeGame.Upgrades[k]+" · Куплено",success);
            },Green,!game.Closed && !game.unlocked[k] && game.cash>=CafeGame.Fees[k]);
        }
    }

    void DrawFinance()
    {
        var p=Sheet("Финансы",game.Closed?"Итоги смены. Продукты и готовые блюда останутся на завтра.":"Рейтинг от 4,5 даёт ещё 20 ₽ за каждый заказ.");
        string[] rows={"Заказы за день","Выручка","Закупки","Улучшения","Прибыль за день","Прибыль вчера"};
        string[] vals={game.served+" из 6   /   ушли "+game.lost,Money(game.revenue),Money(game.purchases),Money(game.investments),Money(game.Profit),game.day>1?Money(game.lastResult):"—"};
        for(int i=0;i<6;i++)
        {
            int y=171+i*62;
            if(i==4) Box(p,34,y,828,61,"F5E2BA");
            Label(p,rows[i],53,y,438,61,24,Ink,i==4?1:0);
            Label(p,vals[i],503,y,349,61,24,i==4 && game.Profit<0?Rust:Green,1);
        }
        var goal=Box(p,34,565,828,147,Green).transform;
        Label(goal,game.Goal?"Цель достигнута! Можно продолжать игру.":"Цель к концу 7-го дня",25,10,785,49,26,Cream,1);
        Label(goal,"Заказы за всё время   "+game.totalServed+" / 32      Рейтинг   "+Stars()+" / 4,5\nБюджет   "+Money(game.cash)+" / 18 000 ₽",25,58,784,77,22,Cream);
    }

    void DrawSettings()
    {
        var p=Sheet("Настройки","Прогресс сохраняется автоматически. Esc открывает паузу.");
        if(confirmReset)
        {
            Label(p,"Начать заново?",46,210,790,72,36,Ink,2);
            Label(p,"Текущий прогресс будет заменён новой игрой.",46,299,812,70,25,Muted);
            Action(p,"Cancel","Отмена",44,413,377,78,()=>Open(4));
            Action(p,"Reset","Сбросить прогресс",464,413,385,78,()=>{
                game=new CafeGame{muted=game.muted}; Open(0);Commit("Новая игра",success);
            },Rust);
            return;
        }
        Label(p,"Звуковые эффекты",48,189,450,71,27,Ink,1);
        Action(p,"Sound",game.muted?"Выключены":"Включены",514,190,326,71,()=>{game.muted=!game.muted;Commit("Настройки сохранены");});
        Action(p,"Save","Сохранить игру",46,307,795,79,()=>Commit("Игра сохранена",success));
        Action(p,"Return","Вернуться к заказам",46,408,795,79,()=>Open(0));
        Action(p,"Restart","Новая игра",46,520,379,73,()=>{confirmReset=true; Refresh();},Rust);
        Action(p,"Quit","Выйти из игры",462,520,379,73,()=>{Save();if(!saveFailed) Application.Quit();else Notify("");},Ink);
        Label(p,"Во время закупок и просмотра других разделов время стоит.",46,621,810,67,21,Muted);
    }
}
