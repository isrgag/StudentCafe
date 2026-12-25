using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Опциональная автоматическая демонстрация. Обычная игра не использует этот слот.
public partial class CafeUIManager
{
    const int Fps=12;
    int frame;
    string folder;
    RectTransform pointer;
    RenderTexture film;
    Texture2D pixels;
    Camera recorder;
    readonly WaitForEndOfFrame endFrame=new WaitForEndOfFrame();

    IEnumerator Record()
    {
        Application.runInBackground=true;
        Time.captureFramerate=Fps;
        film=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
        film.Create();
        pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var cam=recorder=Camera.main;
        cam.targetTexture=film;
        var ui=GetComponent<Canvas>();
        ui.renderMode=RenderMode.ScreenSpaceCamera;
        ui.worldCamera=cam;
        ui.planeDistance=1;
        yield return null;
        yield return null;
        folder=Environment.GetEnvironmentVariable("CAFE_FRAMES");
        if(string.IsNullOrEmpty(folder)) folder=Path.Combine(Application.temporaryCachePath,"CafeDemo");
        Directory.CreateDirectory(folder);
        pointer=Box(transform,0,0,29,29,"FFFCF5").rectTransform;
        Box(pointer,4,4,21,21,Rust);
        pointer.anchoredPosition=new Vector2(881,-864);
        yield return Hold(2);
        yield return Click("Cook0",.5f);
        yield return Click("RatingText",1.3f);
        if(!reviewsPopup || game.reviews.Count!=0 || game.cooking!=0) throw new Exception("Empty reviews failed");
        float paused=game.remaining, waited=game.patience;
        yield return Hold(.55f);
        if(game.remaining!=paused || game.patience!=waited) throw new Exception("Pause failed");
        yield return Click("RatingText",3.2f);
        yield return Click("Serve",2);
        yield return Click("ShopButton",1.9f);
        yield return Click("Buy1x5",1.35f);
        yield return Click("Buy2x5",1.35f);
        yield return Click("Buy3x5",1.35f);
        yield return Click("Buy4x1",1.35f);
        yield return Click("UpgradeButton",2);
        yield return Click("Upgrade0",1.7f);
        yield return Click("MenuButton",1);
        for(int i=1;i<6;i++)
        {
            yield return Click("Cook"+game.Order,2.1f);
            yield return Click("Serve",1.4f);
        }
        yield return Hold(2);
        if(!game.Closed || game.served!=6 || game.cash!=CafeGame.StartCash+game.Profit) throw new Exception("Shift failed");
        yield return Click("RatingText",3.5f);
        if(!reviewsPopup || game.reviews.Count!=6) throw new Exception("Ratings failed");
        yield return Click("CloseReviews",.5f);
        yield return Click("NewDay",1.6f);
        yield return Click("FinanceButton",2);
        yield return Click("SettingsButton",1.5f);
        yield return Click("Sound",.7f);
        yield return Click("Save",1.4f);
        yield return Click("Return",1.5f);
        var saved=CafeSave.Load(file);
        if(saved.day!=2 || saved.totalServed!=6 || !saved.muted || !saved.unlocked[0] || saved.cash!=game.cash ||
           saved.reviews.Count!=6 || saved.reviews[0].person!=0 || saved.reviews[5].person!=5)
            throw new Exception("Reload failed");
        Debug.Log("CAFE DEMO PASS "+game.cash+" frames "+frame);
        Application.Quit();
    }

    IEnumerator Click(string id,float delay)
    {
        var obj=GameObject.Find(id);
        if(!obj || !obj.GetComponent<Button>().IsInteractable()) throw new Exception("Missing button "+id);
        var r=(RectTransform)obj.transform;
        var point=r.TransformPoint(r.rect.center);
        var canvas=(RectTransform)transform;
        var target=(Vector2)canvas.InverseTransformPoint(point)-new Vector2(canvas.rect.xMin,canvas.rect.yMax)+new Vector2(-14,14);
        var start=pointer.anchoredPosition;
        for(int i=1;i<=6;i++)
        {
            pointer.anchoredPosition=Vector2.Lerp(start,target,Mathf.SmoothStep(0,1,i/6f));
            yield return Hold(1f/Fps);
        }
        var events=EventSystem.current;
        var e=new PointerEventData(events){position=RectTransformUtility.WorldToScreenPoint(recorder,point)};
        var results=new List<RaycastResult>();
        events.RaycastAll(e,results);
        if(results.Count==0 || results[0].gameObject!=obj) throw new Exception("Blocked raycast "+id);
        ExecuteEvents.Execute(obj,e,ExecuteEvents.pointerDownHandler);
        yield return Hold(.17f);
        ExecuteEvents.Execute(obj,e,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(obj,e,ExecuteEvents.pointerClickHandler);
        Debug.Log("DEMO "+frame+" "+id);
        yield return Hold(delay);
    }

    IEnumerator Hold(float seconds)
    {
        int count=Mathf.RoundToInt(seconds*Fps);
        for(int i=0;i<count;i++)
        {
            yield return endFrame;
            Canvas.ForceUpdateCanvases();
            recorder.Render();
            var old=RenderTexture.active;
            RenderTexture.active=film;
            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
            RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(folder,frame.ToString("D5")+".jpg"),pixels.EncodeToJPG(93));
            frame++;
        }
    }
}
