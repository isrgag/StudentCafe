using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public partial class CafeUIManager
{
    const int ReviewsPerPage=6;
    RectTransform reviewsPopup;
    Text reviewsArrow;
    CanvasGroup ticketInput, panelInput, navInput;

    void InitReviews()
    {
        var rating=hud[3];
        rating.raycastTarget=true;
        rating.rectTransform.sizeDelta=new Vector2(280,80);
        var button=rating.gameObject.AddComponent<Button>();
        button.targetGraphic=rating;
        var colors=ColorBlock.defaultColorBlock;
        colors.normalColor=colors.selectedColor=C("FFD786");
        colors.highlightedColor=C("FFF1D6");
        colors.pressedColor=C("E5BB7D");
        rating.color=Color.white;
        button.colors=colors;
        button.onClick.AddListener(ToggleReviews);
        reviewsArrow=Label(rating.transform,"▾",232,0,42,80,27,"FFD786",1,true);
    }

    void ToggleReviews()
    {
        if(reviewsPopup) {CloseReviews();return;}
        Sound(tap);
        message.transform.parent.gameObject.SetActive(false);
        // Не даём клавиатуре активировать кнопки под открытой карточкой.
        ticketInput=ticket.GetComponent<CanvasGroup>() ?? ticket.gameObject.AddComponent<CanvasGroup>();
        panelInput=panels[tab].GetComponent<CanvasGroup>() ?? panels[tab].AddComponent<CanvasGroup>();
        var bar=nav[0].transform.parent.gameObject;
        navInput=bar.GetComponent<CanvasGroup>() ?? bar.AddComponent<CanvasGroup>();
        ticketInput.interactable=panelInput.interactable=navInput.interactable=false;
        reviewsPopup=Area(transform,"Оценки гостей",0,0,1920,1080);
        reviewsPopup.anchorMin=reviewsPopup.anchorMax=reviewsPopup.pivot=Vector2.one*.5f;
        reviewsArrow.text="▴";
        Progress();
        DrawReviews(0);
        if(demo && pointer) pointer.SetAsLastSibling();
    }

    void CloseReviews()
    {
        if(!reviewsPopup) return;
        ticketInput.interactable=panelInput.interactable=navInput.interactable=true;
        reviewsPopup.gameObject.SetActive(false);
        Destroy(reviewsPopup.gameObject);
        reviewsPopup=null;
        reviewsArrow.text="▾";
        if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        Progress();
        Sound(tap);
    }

    void DrawReviews(int index)
    {
        Clear(reviewsPopup);
        var shade=Box(reviewsPopup,0,90,1920,990,"26120A91");
        shade.sprite=null;
        shade.raycastTarget=true;
        var outside=shade.gameObject.AddComponent<Button>();
        outside.transition=Selectable.Transition.None;
        outside.onClick.AddListener(CloseReviews);
        var p=PaperBox(reviewsPopup,525,139,870,806);
        p.GetComponent<Image>().raycastTarget=true;
        Label(p,"Оценки гостей",36,16,650,70,38,Ink,2);
        Action(p,"CloseReviews","×",766,20,64,60,CloseReviews,Rust,true,34);
        int count=game.reviews.Count;
        int pages=Mathf.Max(1,(count+ReviewsPerPage-1)/ReviewsPerPage);
        Label(p,"Рейтинг кафе   "+Stars()+" / 5      ·      Оценок   "+count,38,83,775,42,22,Green,1);
        Box(p,35,135,792,3,"D4AD78");
        if(count==0)
        {
            Art(p,6,355,231,152);
            Label(p,"Пока нет оценок",36,403,790,57,31,Ink,2,true);
            Label(p,"Здесь появится оценка, когда гость получит заказ\nили уйдёт из кафе.",36,470,790,90,23,Muted,0,true);
        }
        for(int i=0;i<ReviewsPerPage;i++)
        {
            int j=count-1-index*ReviewsPerPage-i;
            if(j<0) break;
            var r=game.reviews[j];
            var row=Box(p,30,155+i*90,802,82,i%2==0?"F6E5C6":"FBF0DC").transform;
            Art(row,r.person,14,4,74);
            Label(row,CafeGame.Names[r.person],108,4,254,43,24,Ink,1);
            string status=r.score==1?"Не дождался заказа":r.score==2?"Отказ в обслуживании":CafeGame.Food[r.dish];
            Label(row,"День "+r.day+"   ·   "+status,109,42,458,34,19,Muted);
            Label(row,new string('★',r.score),526,13,170,54,30,"B46019",0);
            Label(row,r.score+" / 5",687,13,102,54,22,Ink,1,true);
        }
        Box(p,35,705,792,3,"D4AD78");
        if(pages==1)
            Label(p,"Нажмите на рейтинг или Esc, чтобы вернуться",30,720,802,59,20,Muted,0,true);
        else
        {
            Action(p,"NewerReviews","Новее",35,721,206,59,()=>DrawReviews(index-1),Green,index>0);
            Label(p,(index+1)+" / "+pages,261,721,340,59,22,Ink,1,true);
            Action(p,"OlderReviews","Раньше",621,721,206,59,()=>DrawReviews(index+1),Green,index+1<pages);
        }
    }
}
