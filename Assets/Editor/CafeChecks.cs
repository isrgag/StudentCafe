using UnityEngine;
using UnityEditor;
using System;
using System.IO;

public static class CafeChecks
{
    [MenuItem("StudentCafe/Test game rules")]
    public static void Run()
    {
        int checks=0;
        void Check(bool ok,string label)
        {
            if (!ok) throw new Exception("Cafe test failed: "+label);
            checks++;
            Debug.Log("PASS "+label);
        }
        var g=new CafeGame();
        Check(g.Valid() && !g.Serve() && !g.NextDay(),"initial state");
        Check(!g.Buy(0,-1) && g.Buy(0,5) && g.cash==14825 && g.stock[0]==7,"purchase");
        g.stock[0]=99;
        Check(!g.Buy(0,1) && g.purchases==175,"storage limit");
        g.cash=15;
        Check(!g.Buy(1,1) && !g.Upgrade(1),"budget guard");
        g=new CafeGame();
        Check(g.Cook(0) && !g.Cook(1) && g.stock[0]==1 && g.stock[1]==2,"kitchen lock");
        Check(g.Tick(2)==CafeGame.Change.None && !g.Serve(),"no early serving");
        Check(g.Tick(1)==CafeGame.Change.Cooked && g.Serve() && g.cash==15180 && g.rating==41,"first sale");
        Check(g.Tick(60)==CafeGame.Change.Left && g.lost==1 && g.rating==38,"timeout");
        Check(g.Upgrade(0) && !g.Upgrade(0) && g.Duration==1.5f,"appliance");
        Check(g.Upgrade(1) && g.patience==80 && g.Upgrade(2) && g.Price(0)==220,"chair and display");
        Check(g.Profit==-2620 && g.cash==15000+g.Profit,"cash reconciliation");
        g=new CafeGame();
        g.stock[0]=0;
        Check(!g.Cook(0) && g.stock[1]==3,"missing beans");
        g.stock[0]=1;
        Check(g.Cook(1) && g.Tick(3)==CafeGame.Change.Cooked && !g.Serve(),"wrong order");
        g.Cook(0);
        g.Tick(.5f);
        string file=Path.Combine(Application.temporaryCachePath,"CafeTest-"+Guid.NewGuid()+".json");
        Check(CafeSave.Store(file,g) && CafeSave.Load(file).remaining==2.5f,"save mid-cooking");
        g.Tick(1);
        Check(CafeSave.Store(file,g) && CafeSave.Load(file).remaining==1.5f,"overwrite");
        File.WriteAllText(file,"{}");
        Check(CafeSave.Load(file).remaining==2.5f,"backup");
        File.Delete(file); File.Delete(file+".bak");
        g=new CafeGame();
        for(int day=1;day<=7;day++)
        {
            for(int i=0;i<6;i++)
            {
                int d=g.Order;
                for(int j=0;j<2;j++)
                {
                    int k=CafeGame.Recipes[d,j];
                    if(g.stock[k]==0 && !g.Buy(k,1)) throw new Exception("restock");
                }
                if(!g.Cook(d) || g.Tick(3)!=CafeGame.Change.Cooked || !g.Serve()) throw new Exception("shift");
            }
            Check(g.Closed && g.Valid() && !g.Buy(1,1) && !g.Cook(0) && g.NextDay(),"day "+day);
        }
        Check(g.Goal && g.rating==50 && g.totalServed==42 && g.day==8,"week goal");
        Check(g.reviews.Count==42 && g.reviews[0].day==1 && g.reviews[41].day==7,"seven days of reviews");
        g=new CafeGame();
        Check(!g.Serve() && g.reviews.Count==0,"no rating before service");
        g.Cook(0);
        g.Tick(3);
        g.Serve();
        Check(g.reviews[0].person==0 && g.reviews[0].dish==0 && g.reviews[0].score==5,"first guest and order");
        g.Cook(1);
        g.Tick(25);
        g.Serve();
        Check(g.reviews[1].person==1 && g.reviews[1].score==4,"regular wait");
        g.Cook(2);
        g.Tick(50);
        g.Serve();
        Check(g.reviews[2].person==2 && g.reviews[2].score==3,"long wait");
        g.Miss();
        g.Tick(60);
        Check(g.reviews[3].score==2 && g.reviews[4].score==1,"refusal and timeout");
        g.Miss();
        g.Miss();
        g.NextDay();
        Check(g.reviews.Count==6 && g.day==2,"no duplicate ratings on close");
        Check(CafeSave.Store(file,g) && CafeSave.Load(file).reviews[4].score==1,"saved ratings");
        var old=new CafeGame{cash=15180,served=1,totalServed=1,revenue=180,rating=41,version=1};
        File.WriteAllText(file,JsonUtility.ToJson(old).Replace("\"reviews\":[],",""));
        var migrated=CafeSave.Load(file);
        Check(migrated.version==2 && migrated.cash==15180 && migrated.rating==41 && migrated.reviews.Count==0,"legacy save migration");
        File.Delete(file);
        Debug.Log("CAFE TESTS PASSED "+checks);
    }
}
