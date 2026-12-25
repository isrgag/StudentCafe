using System;
using System.Collections.Generic;

// Состояние смены. Все суммы целые, рейтинг хранится в десятых долях звезды.
[Serializable]
public class CafeGame
{
    public const int Guests = 6, StartCash = 15000;
    public static readonly string[] Names = {"Аня","Илья","Алина","Максим","Лиза","Тимур"};
    public static readonly string[] Food = {"Капучино","Сэндвич","Булочка с корицей"};
    public static readonly string[] Goods = {"Кофейные зёрна","Молоко","Хлеб","Сыр и томаты","Тесто с корицей"};
    public static readonly int[] Costs = {35,20,25,55,30};
    public static readonly int[] Prices = {180,230,150};
    public static readonly int[,] Recipes = {{0,1},{2,3},{4,1}};
    public static readonly string[] Upgrades = {"Кухонный комбайн","Уютные кресла","Витрина у кассы"};
    public static readonly int[] Fees = {900,700,1200};

    [Serializable]
    public struct Review
    {
        public int day, person, dish, score;
    }

    public List<Review> reviews=new List<Review>();
    public int version=2, day=1, cash=StartCash, rating=40, served, lost, totalServed;
    public int revenue, purchases, investments, lastResult;
    public int[] stock={2,3,1,1,1}, ready={0,0,0};
    public bool[] unlocked={false,false,false};
    public int cooking=-1;
    public float remaining, patience=60;
    public bool started, muted;

    public int Profit => revenue-purchases-investments;
    public int Guest => served+lost;
    public int Person => (Guest+day-1)%Guests;
    public int Order => (new[]{0,1,2,1,0,2}[Guest%Guests]+day-1)%3;
    public bool Closed => Guest>=Guests;
    public bool Goal => totalServed>=32 && rating>=45 && cash>=18000;
    public float Wait => unlocked[1] ? 80 : 60;
    public float Duration => unlocked[0] ? 1.5f : 3;
    public int Price(int dish) => Prices[dish]+(unlocked[2]?40:0)+(rating>=45?20:0);

    public bool Buy(int index,int amount)
    {
        if (index<0 || index>=5 || (amount!=1 && amount!=5)) return false;
        int cost = Costs[index]*amount;
        if (Closed || cash<cost || stock[index]+amount>99) return false;
        cash-=cost;
        purchases+=cost;
        stock[index]+=amount;
        return true;
    }

    public bool Upgrade(int index)
    {
        if (Closed || index<0 || index>=3 || unlocked[index] || Fees[index]>cash) return false;
        unlocked[index]=true;
        cash-=Fees[index];
        investments+=Fees[index];
        if (index==1) patience+=20;
        if (index==0 && cooking>=0) remaining/=2;
        return true;
    }

    public bool CanCook(int dish) => !Closed && cooking<0 && dish>=0 && dish<3 &&
        stock[Recipes[dish,0]]>0 && stock[Recipes[dish,1]]>0 && ready[dish]<9;

    public bool Cook(int dish)
    {
        if (!CanCook(dish)) return false;
        stock[Recipes[dish,0]]--;
        stock[Recipes[dish,1]]--;
        cooking=dish;
        remaining=Duration;
        started=true;
        return true;
    }

    public enum Change { None, Cooked, Left }

    public Change Tick(float seconds)
    {
        if (Closed || !started || seconds<=0) return Change.None;
        var result=Change.None;
        if (cooking>=0)
        {
            remaining-=seconds;
            if (remaining<=0)
            {
                FinishCooking();
                result=Change.Cooked;
            }
        }
        patience-=seconds;
        if (patience>0) return result;
        Miss(true);
        return Change.Left;
    }

    void FinishCooking()
    {
        ready[cooking]++;
        cooking=-1;
        remaining=0;
    }

    public bool Serve()
    {
        if (Closed || ready[Order]==0) return false;
        int income=Price(Order);
        // Оценка гостя зависит от доли оставшегося времени. Репутация кафе
        // по-прежнему учитывает факт выполнения заказа.
        RecordReview(patience>=Wait*2/3 ? 5 : patience>=Wait/3 ? 4 : 3);
        ready[Order]--;
        cash+=income;
        revenue+=income;
        served++;
        totalServed++;
        rating=Math.Min(50,rating+1);
        Next();
        return true;
    }

    void RecordReview(int score)
    {
        reviews.Add(new Review{day=day,person=Person,dish=Order,score=score});
    }

    public void Miss(bool expired=false)
    {
        if (Closed) return;
        RecordReview(expired ? 1 : 2);
        lost++;
        rating=Math.Max(10,rating-3);
        Next();
    }

    void Next()
    {
        started=true;
        patience=Wait;
        if (Closed && cooking>=0) FinishCooking();
    }

    public bool NextDay()
    {
        if (!Closed) return false;
        lastResult=Profit;
        day++;
        served=lost=purchases=investments=revenue=0;
        started=false;
        // Минимальная поставка от университета при исчерпании оборотных средств.
        if (cash<80)
            for(int i=0;i<5;i++) stock[i]=Math.Max(stock[i],i==1?2:1);
        return true;
    }

    public bool Valid()
    {
        if (version!=2 || reviews==null || stock?.Length!=5 || ready?.Length!=3 || unlocked?.Length!=3 ||
            day<1 || day>100000 || cash<0 || rating<10 || rating>50 || served<0 || lost<0 ||
            Guest>Guests || totalServed<served || cooking< -1 || cooking>2 ||
            !(remaining>=0 && remaining<=3) || !(patience>0 && patience<=Wait)) return false;
        if (reviews.Count>(day-1)*Guests+Guest) return false;
        int lastDay=0;
        foreach (var review in reviews)
        {
            if (review.day<1 || review.day<lastDay || review.day>day || review.person<0 ||
                review.person>=Names.Length || review.dish<0 || review.dish>=Food.Length ||
                review.score<1 || review.score>5) return false;
            lastDay=review.day;
        }
        return Array.TrueForAll(stock,n=>n>=0 && n<=99) && Array.TrueForAll(ready,n=>n>=0 && n<=9);
    }
}
