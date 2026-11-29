using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: تُحفَظ إعدادات مراحل القصة وتُطبَّق على المشهد، ويُحفَظ التقدم والنجوم.

// الغرض: تُمثَّل إعدادات المرحلة الواحدة.
public class LevelDef
{
    public int number;
    public string name;
    public string scene;
    public bool useSceneSettings;
    public string[] recipes;
    public float time = 180f;
    public float patience = 60f;
    public int maxOrders = 1;
    public float nextOrderDelay = 4f;
    public int[] stars = { 60, 100, 140 };
    public bool rushHour;
    public bool hurryGuests;
    public string cardLabel, cardTitle, cardText;
    public string[] captions;
    public string firstServe = "They love it!";
    public string missed = "Oops... I was too slow.";
    public string hurry = "Hurry, almost out of time!";
    // مراحل البيت: طلبات محددة لكل فرد، والمرحلة تخلص لما يخلصون (النجوم حسب الوقت)
    public string[] meal, mealWho;
    public float[] starTimes;
    public string doneWho, doneLine;
}

// الغرض: تُدار قائمة المراحل والمرحلة الحالية.
public static class LevelData
{
    public static int Current = -1;

    // للتجربة فقط: F8 في القائمة يفتح كل المراحل (يشتغل داخل محرر Unity بس).
    public static bool UnlockAll;

    // الغرض: تُحدَّد بداية ونهاية كل فصل: البيت 1-4، عربة الأكل 5-14، المطعم 15-34.
    public static readonly int[] ChapterFirst = { 1, 5, 15 };
    public static readonly int[] ChapterLast = { 4, 14, 34 };
    public static readonly string[] ChapterNames = { "Home Kitchen", "The Food Truck", "The Restaurant" };

    // الغرض: يُرجَع رقم الفصل (1، 2، 3) لرقم المرحلة.
    public static int ChapterOf(int number)
    {
        for (int c = 0; c < ChapterLast.Length; c++) if (number <= ChapterLast[c]) return c + 1;
        return ChapterLast.Length;
    }

    // الغرض: أسماء مراحل المطعم القادمة (تطلع مقفلة "قريباً").
    public static readonly string[] SoonNames =
    {
        "Opening Day", "First Regulars", "Rainy Afternoon", "Office Lunch Rush", "Birthday Booking",
        "Kids' Menu Day", "The Food Critic", "Weekend Brunch", "Power Cut", "Graduation Party",
        "Ramadan Iftar", "Eid Morning", "Cooking on TV", "New Chef Joins", "Wedding Catering",
        "Winter Nights", "Full House", "The Big Review", "Opening a Second Branch", "One Year Anniversary",
    };

    public static readonly LevelDef[] Levels =
    {
        // ===== الفصل 1: مطبخ البيت =====
        new LevelDef
        {
            number = 1, name = "Dinner for Mom", scene = "level1", useSceneSettings = true,
        },
        new LevelDef
        {
            number = 2, name = "Morning Coffee", scene = "level1",
            recipes = new[] { "COFFEE", "CORNFLAKES" },
            meal = new[] { "COFFEE", "CORNFLAKES", "COFFEE" }, mealWho = new[] { "Dad", "Sister", "Mom" },
            starTimes = new[] { 75f, 120f }, maxOrders = 2, nextOrderDelay = 3f,
            doneWho = "Dad", doneLine = "Thanks, Nina! Okay everyone, let's go, we're late!",
            cardLabel = "LEVEL 2", cardTitle = "Morning Coffee",
            cardText = "Mom told Dad about last night's dinner.\nNow the family wants Nina to make breakfast\nbefore school and work. Be quick, they can't be late!",
            captions = new[] { "Good morning! Breakfast time.", "Coffee for Dad and Mom, cereal with milk for my sister." },
            firstServe = "Dad loves his coffee!", hurry = "They're about to leave, hurry!",
        },
        new LevelDef
        {
            number = 3, name = "Study Night", scene = "level1",
            recipes = new[] { "COFFEE", "MATCHA LATTE", "SANDWICH" },
            meal = new[] { "MATCHA LATTE", "SANDWICH", "COFFEE", "SANDWICH", "MATCHA LATTE", "SANDWICH" },
            mealWho = new[] { "Sara", "Sister", "Lulu" },
            starTimes = new[] { 210f, 300f }, maxOrders = 2, nextOrderDelay = 4f,
            doneWho = "Sister", doneLine = "You saved our night, Nina! Back to studying...",
            cardLabel = "LEVEL 3", cardTitle = "Study Night",
            cardText = "Exams are tomorrow and my sister's friends\nSara and Lulu are studying at our house.\nThey need drinks and snacks, two orders at once!",
            captions = new[] { "Nobody is sleeping tonight...", "Tip: Matcha = hot water, whisk, then milk." },
            firstServe = "That should keep them awake!", hurry = "They need more coffee, hurry!",
        },
        new LevelDef
        {
            number = 4, name = "Nina's Birthday", scene = "level1",
            recipes = new[] { "BIRTHDAY CAKE" },
            meal = new[] { "BIRTHDAY CAKE" }, mealWho = new[] { "Family" },
            starTimes = new[] { 90f, 150f }, maxOrders = 1, nextOrderDelay = 3f,
            doneWho = "Mom", doneLine = "Happy birthday, sweetie! You baked your own cake?!",
            cardLabel = "CHAPTER 1 FINAL", cardTitle = "Nina's Birthday",
            cardText = "Today is Nina's birthday and the whole family is here,\neven Grandma! Nina wants to bake\nher own birthday cake, all by herself!",
            captions = new[] { "It's my birthday! Time to bake my cake.", "Tip: Flour + egg + milk in the bowl, mix, bake, then add strawberries." },
            firstServe = "Mom is smiling!", missed = "No no no, not today!", hurry = "Rush hour! Make it count!",
        },

        // ===== الفصل 2: عربة الأكل =====
        new LevelDef
        {
            number = 5, name = "First Day on the Road", scene = "level2",
            recipes = new[] { "SALAD", "BURGER" },
            time = 180f, patience = 80f, maxOrders = 1, nextOrderDelay = 5f,
            stars = new[] { 80, 140, 200 },
            cardLabel = "CHAPTER 2", cardTitle = "The Food Truck",
            cardText = "Grandma's old truck has a grill!\nNina parks it at the park for her first day.\nPeople walking by want burgers.",
            captions = new[] { "My first real customers...", "Tip: Put raw meat on the grill. Take it off when it turns brown!" },
            firstServe = "My first customer loved it!", missed = "Oh no... a customer walked away.", hurry = "The park is closing, hurry!",
        },
        new LevelDef
        {
            number = 6, name = "School Pick-Up", scene = "level2",
            recipes = new[] { "BURGER", "SANDWICH", "SALAD" },
            time = 180f, patience = 60f, maxOrders = 2, nextOrderDelay = 4.5f,
            stars = new[] { 110, 180, 250 },
            rushHour = true,
            cardLabel = "LEVEL 6", cardTitle = "School Pick-Up",
            cardText = "Nina parks next to a school.\nWhen the bell rings, parents and kids\nall come at once!",
            captions = new[] { "Waiting for the bell...", "Rush hour comes when school is out!" },
            firstServe = "The kids love it!", hurry = "School's out! Orders are coming faster!",
        },
        new LevelDef
        {
            number = 7, name = "Beach Weekend", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "SANDWICH" },
            time = 200f, patience = 55f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 140, 220, 300 },
            hurryGuests = true,
            cardLabel = "NEW CHALLENGE", cardTitle = "Hurry Guest",
            cardText = "A sunny weekend at the beach!\nSome swimmers are in a rush: their order shows HURRY x2.\nHalf the time, but double the points!",
            captions = new[] { "The beach is packed today!", "Tip: Orders marked HURRY give double points." },
            firstServe = "Perfect beach snack!", hurry = "The sun is setting, hurry!",
        },
        new LevelDef
        {
            number = 8, name = "Night Market", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SANDWICH" },
            time = 200f, patience = 55f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 150, 230, 310 },
            cardLabel = "LEVEL 8", cardTitle = "Night Market",
            cardText = "Nina joins the weekend night market.\nLights everywhere, music playing,\nand a long line of hungry people!",
            captions = new[] { "I love the lights here...", "The line is getting longer!" },
            firstServe = "The night crowd loves it!", hurry = "The market is closing, hurry!",
        },
        new LevelDef
        {
            number = 9, name = "Football Match", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "SANDWICH" },
            time = 200f, patience = 50f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 160, 240, 320 },
            rushHour = true,
            cardLabel = "LEVEL 9", cardTitle = "Football Match",
            cardText = "Nina parks outside the stadium.\nAt half time, every fan comes running\nfor a burger. Get ready!",
            captions = new[] { "Listen to the crowd!", "Half time is the rush hour!" },
            firstServe = "Goal! They love it!", hurry = "Half time! Orders are coming faster!",
        },
        new LevelDef
        {
            number = 10, name = "Rainy Day", scene = "level2",
            recipes = new[] { "SANDWICH", "CHEESE SALAD", "BURGER" },
            time = 180f, patience = 45f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 140, 220, 300 },
            hurryGuests = true,
            cardLabel = "LEVEL 10", cardTitle = "Rainy Day",
            cardText = "It's raining and people don't want to wait\noutside the truck for long.\nLess patience today!",
            captions = new[] { "Everyone is under umbrellas...", "Serve the HURRY orders first!" },
            firstServe = "A warm meal on a rainy day!", hurry = "They're getting wet, hurry!",
        },
        new LevelDef
        {
            number = 11, name = "Farmers Market", scene = "level2",
            recipes = new[] { "SALAD", "CHEESE SALAD", "SANDWICH" },
            time = 180f, patience = 55f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 130, 210, 290 },
            cardLabel = "LEVEL 11", cardTitle = "Farmers Market",
            cardText = "A morning market full of fresh vegetables.\nPeople here want healthy food,\nso salads are popular today!",
            captions = new[] { "Everything here is so fresh!", "Lots of salads today." },
            firstServe = "Fresh and tasty!", hurry = "The market is ending, hurry!",
        },
        new LevelDef
        {
            number = 12, name = "Office Street Lunch", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SANDWICH", "SALAD" },
            time = 200f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.5f,
            stars = new[] { 180, 270, 360 },
            rushHour = true, hurryGuests = true,
            cardLabel = "LEVEL 12", cardTitle = "Office Street Lunch",
            cardText = "Nina parks between big office buildings.\nEveryone has a short lunch break,\nso three orders can come at once!",
            captions = new[] { "Their lunch break is only one hour...", "Three orders at once now!" },
            firstServe = "Back to work happy!", hurry = "Lunch break is over soon, hurry!",
        },
        new LevelDef
        {
            number = 13, name = "Desert Camp", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "CHEESE SALAD", "SANDWICH" },
            time = 210f, patience = 50f, maxOrders = 3, nextOrderDelay = 3.5f,
            stars = new[] { 190, 280, 370 },
            hurryGuests = true,
            cardLabel = "LEVEL 13", cardTitle = "Desert Camp",
            cardText = "Winter is here and families go camping\nin the desert. Nina drives the truck\nto the camp for a big night!",
            captions = new[] { "The stars are so bright out here.", "Families are coming from every tent!" },
            firstServe = "Perfect for a cold night!", hurry = "It's getting late, hurry!",
        },
        new LevelDef
        {
            number = 14, name = "City Food Festival", scene = "level2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "CHEESE SALAD", "SANDWICH" },
            time = 240f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.2f,
            stars = new[] { 220, 320, 420 },
            rushHour = true, hurryGuests = true,
            cardLabel = "CHAPTER 2 FINAL", cardTitle = "City Food Festival",
            cardText = "The biggest street food festival in the city!\nJudges are walking around tasting everything.\nEverything you learned, all at once. Win this!",
            captions = new[] { "So many trucks... I have to stand out.", "The judges are coming!" },
            firstServe = "The judges look impressed!", missed = "No! Not in front of the judges!", hurry = "Final rush! Make it count!",
        },

        // ===== الفصل 3: المطعم =====
        new LevelDef
        {
            number = 15, name = "Opening Day", scene = "level3",
            recipes = new[] { "BURGER", "SALAD", "FRIES" },
            time = 180f, patience = 70f, maxOrders = 2, nextOrderDelay = 5f,
            stars = new[] { 100, 170, 240 },
            cardLabel = "CHAPTER 3", cardTitle = "The Restaurant",
            cardText = "The food truck made Nina famous in the city.\nNow she has her own small restaurant!\nToday is the grand opening.",
            captions = new[] { "My own restaurant... I can't believe it!", "Tip: Chop the potato, then fry it in the fryer for FRIES." },
            firstServe = "The first guest loved it!", hurry = "The first day is almost over, hurry!",
        },
        new LevelDef
        {
            number = 16, name = "First Regulars", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "FRIES" },
            time = 180f, patience = 65f, maxOrders = 2, nextOrderDelay = 4.5f,
            stars = new[] { 120, 190, 260 },
            cardLabel = "LEVEL 16", cardTitle = "First Regulars",
            cardText = "Some people came back for a second time!\nThey already know what they like,\nso don't keep them waiting.",
            captions = new[] { "They came back! That means they liked it.", "Regulars order fast." },
            firstServe = "Same as last time? Coming right up!", hurry = "They have to go soon, hurry!",
        },
        new LevelDef
        {
            number = 17, name = "Rainy Afternoon", scene = "level3",
            recipes = new[] { "SANDWICH", "COFFEE", "MATCHA LATTE", "FRIES" },
            time = 180f, patience = 60f, maxOrders = 2, nextOrderDelay = 4.5f,
            stars = new[] { 120, 190, 260 },
            cardLabel = "LEVEL 17", cardTitle = "Rainy Afternoon",
            cardText = "It's raining outside and people want\nsomething warm. Drinks are popular today!",
            captions = new[] { "Listen to the rain...", "Tip: Matcha = hot water, whisk, then milk." },
            firstServe = "A warm drink on a rainy day!", hurry = "The rain is stopping, hurry!",
        },
        new LevelDef
        {
            number = 18, name = "Office Lunch Rush", scene = "level3",
            recipes = new[] { "BURGER", "SANDWICH", "SALAD", "FRIES" },
            time = 200f, patience = 55f, maxOrders = 3, nextOrderDelay = 4f,
            stars = new[] { 170, 260, 350 },
            rushHour = true,
            cardLabel = "LEVEL 18", cardTitle = "Office Lunch Rush",
            cardText = "The office next door found Nina's.\nAt lunch time everyone comes at once,\nthree orders together!",
            captions = new[] { "Here comes the office crowd!", "Rush hour starts at 1:00." },
            firstServe = "Back to work full and happy!", hurry = "Lunch break is almost over!",
        },
        new LevelDef
        {
            number = 19, name = "Birthday Booking", scene = "level3",
            recipes = new[] { "CHEESEBURGER", "FRIES", "SALAD", "COFFEE" },
            time = 200f, patience = 60f, maxOrders = 3, nextOrderDelay = 4f,
            stars = new[] { 170, 260, 350 },
            cardLabel = "LEVEL 19", cardTitle = "Birthday Booking",
            cardText = "A family booked the whole place\nfor a birthday party tonight.\nBalloons everywhere!",
            captions = new[] { "Happy birthday to them!", "A big table means many orders." },
            firstServe = "The birthday girl is happy!", hurry = "The cake is coming out, hurry!",
        },
        new LevelDef
        {
            number = 20, name = "Kids' Menu Day", scene = "level3",
            recipes = new[] { "BURGER", "FRIES", "SANDWICH" },
            time = 180f, patience = 50f, maxOrders = 3, nextOrderDelay = 4f,
            stars = new[] { 160, 250, 340 },
            hurryGuests = true,
            cardLabel = "LEVEL 20", cardTitle = "Kids' Menu Day",
            cardText = "Kids eat for half price today!\nKids are hungry and not patient at all.",
            captions = new[] { "So many kids...", "Kids don't wait long, be fast!" },
            firstServe = "The kids love the fries!", hurry = "The kids are getting loud, hurry!",
        },
        new LevelDef
        {
            number = 21, name = "The Food Critic", scene = "level3",
            recipes = new[] { "CHEESEBURGER", "CHEESE SALAD", "MATCHA LATTE", "FRIES" },
            time = 200f, patience = 55f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 180, 270, 360 },
            cardLabel = "NEW CHALLENGE", cardTitle = "The Food Critic",
            cardText = "A famous food critic is eating here tonight.\nEverything has to be perfect.\nYou need more points for 3 stars!",
            captions = new[] { "Is that... THE food critic?", "Don't burn anything tonight." },
            firstServe = "The critic is writing something good!", missed = "No! The critic saw that!", hurry = "The critic is waiting, hurry!",
        },
        new LevelDef
        {
            number = 22, name = "Weekend Brunch", scene = "level3",
            recipes = new[] { "COFFEE", "MATCHA LATTE", "SANDWICH", "SALAD", "CHEESE SALAD" },
            time = 200f, patience = 55f, maxOrders = 3, nextOrderDelay = 4f,
            stars = new[] { 180, 270, 360 },
            cardLabel = "LEVEL 22", cardTitle = "Weekend Brunch",
            cardText = "Weekend brunch is the new trend.\nCoffee, matcha and light food,\nwith fresh flowers on every table.",
            captions = new[] { "Brunch time!", "Drinks and salads, lots of them." },
            firstServe = "Perfect brunch!", hurry = "Brunch is ending soon, hurry!",
        },
        new LevelDef
        {
            number = 23, name = "Power Cut", scene = "level3",
            recipes = new[] { "SALAD", "CHEESE SALAD", "SANDWICH", "FRIES" },
            time = 180f, patience = 50f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 150, 230, 310 },
            cardLabel = "LEVEL 23", cardTitle = "Power Cut",
            cardText = "The power went out in the whole street!\nThe coffee machine is off,\nbut Nina keeps cooking by candlelight.",
            captions = new[] { "It's so dark in here...", "No coffee tonight, only food." },
            firstServe = "Even in the dark, it's delicious!", hurry = "The guests can't see, hurry!",
        },
        new LevelDef
        {
            number = 24, name = "Graduation Party", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "FRIES", "COFFEE" },
            time = 200f, patience = 55f, maxOrders = 3, nextOrderDelay = 3.8f,
            stars = new[] { 190, 280, 370 },
            rushHour = true,
            cardLabel = "LEVEL 24", cardTitle = "Graduation Party",
            cardText = "A whole class is celebrating graduation here.\nThey're happy, loud and very hungry!",
            captions = new[] { "Congrats to all of them!", "Burgers and fries for everyone." },
            firstServe = "Best graduation food ever!", hurry = "The photos are starting, hurry!",
        },
        new LevelDef
        {
            number = 25, name = "Ramadan Iftar", scene = "level3",
            recipes = new[] { "SALAD", "SANDWICH", "COFFEE", "MATCHA LATTE", "FRIES" },
            time = 210f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.5f,
            stars = new[] { 200, 300, 400 },
            rushHour = true,
            cardLabel = "LEVEL 25", cardTitle = "Ramadan Iftar",
            cardText = "It's Ramadan. Everyone arrives just before\nsunset and wants to eat at the same time.\nGet ready for the iftar rush!",
            captions = new[] { "The lanterns look so beautiful.", "When the timer hits 1:00, it's iftar time!" },
            firstServe = "Iftar is served!", hurry = "It's almost sunset, hurry!",
        },
        new LevelDef
        {
            number = 26, name = "Eid Morning", scene = "level3",
            recipes = new[] { "COFFEE", "MATCHA LATTE", "SANDWICH", "CHEESE SALAD" },
            time = 200f, patience = 55f, maxOrders = 3, nextOrderDelay = 3.8f,
            stars = new[] { 190, 280, 370 },
            hurryGuests = true,
            cardLabel = "LEVEL 26", cardTitle = "Eid Morning",
            cardText = "Eid Mubarak! Families come in their\nnew clothes for a happy breakfast.",
            captions = new[] { "Eid Mubarak, everyone!", "Lots of coffee this morning." },
            firstServe = "Eid breakfast is perfect!", hurry = "They have more visits today, hurry!",
        },
        new LevelDef
        {
            number = 27, name = "Cooking on TV", scene = "level3",
            recipes = new[] { "CHEESEBURGER", "FRIES", "CHEESE SALAD", "MATCHA LATTE" },
            time = 200f, patience = 55f, maxOrders = 2, nextOrderDelay = 4f,
            stars = new[] { 190, 280, 370 },
            hurryGuests = true,
            cardLabel = "LEVEL 27", cardTitle = "Cooking on TV",
            cardText = "A TV show is filming Nina's kitchen!\nEveryone at home is watching.\nDon't make mistakes on camera!",
            captions = new[] { "We're live? Okay... smile, Nina.", "HURRY orders give double points." },
            firstServe = "The audience loves it!", missed = "Oh no, that was on TV!", hurry = "The show is ending, hurry!",
        },
        new LevelDef
        {
            number = 28, name = "New Chef Joins", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "SANDWICH", "FRIES" },
            time = 210f, patience = 55f, maxOrders = 3, nextOrderDelay = 3.6f,
            stars = new[] { 210, 310, 410 },
            rushHour = true,
            cardLabel = "LEVEL 28", cardTitle = "New Chef Joins",
            cardText = "The restaurant is so busy that Nina\nhired her first chef! Today she shows him\nhow everything works, the fast way.",
            captions = new[] { "Watch me, this is how we do it here.", "Faster orders today." },
            firstServe = "See? That's how it's done!", hurry = "Show him how fast we are!",
        },
        new LevelDef
        {
            number = 29, name = "Wedding Catering", scene = "level3",
            recipes = new[] { "CHEESEBURGER", "CHEESE SALAD", "SANDWICH", "COFFEE", "FRIES" },
            time = 220f, patience = 55f, maxOrders = 3, nextOrderDelay = 3.5f,
            stars = new[] { 220, 320, 420 },
            hurryGuests = true,
            cardLabel = "LEVEL 29", cardTitle = "Wedding Catering",
            cardText = "Nina's is cooking for a wedding tonight!\nWhite flowers, lights, and a lot of guests.\nThis has to be perfect.",
            captions = new[] { "A wedding! No pressure...", "Many guests, three orders at once." },
            firstServe = "The bride loved it!", hurry = "The dinner is starting, hurry!",
        },
        new LevelDef
        {
            number = 30, name = "Winter Nights", scene = "level3",
            recipes = new[] { "COFFEE", "MATCHA LATTE", "BURGER", "SANDWICH" },
            time = 200f, patience = 50f, maxOrders = 3, nextOrderDelay = 3.6f,
            stars = new[] { 210, 310, 410 },
            rushHour = true,
            cardLabel = "LEVEL 30", cardTitle = "Winter Nights",
            cardText = "Winter is here. Cold rainy nights\nmake people want hot drinks\nand warm food.",
            captions = new[] { "It's so cozy in here tonight.", "Hot drinks sell fast in winter." },
            firstServe = "A warm night at Nina's!", hurry = "It's getting late, hurry!",
        },
        new LevelDef
        {
            number = 31, name = "Full House", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "CHEESE SALAD", "SANDWICH", "FRIES" },
            time = 220f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.2f,
            stars = new[] { 230, 340, 450 },
            rushHour = true, hurryGuests = true,
            cardLabel = "LEVEL 31", cardTitle = "Full House",
            cardText = "Every table is full and there's a line\noutside the door! Everything on the menu,\nas fast as you can.",
            captions = new[] { "Not one empty chair!", "Everything on the menu today." },
            firstServe = "Another happy table!", hurry = "The line is getting longer, hurry!",
        },
        new LevelDef
        {
            number = 32, name = "The Big Review", scene = "level3",
            recipes = new[] { "CHEESEBURGER", "FRIES", "MATCHA LATTE", "CHEESE SALAD", "COFFEE" },
            time = 220f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.2f,
            stars = new[] { 240, 350, 460 },
            rushHour = true, hurryGuests = true,
            cardLabel = "LEVEL 32", cardTitle = "The Big Review",
            cardText = "The critic's review is in the newspaper today!\nIt says: The best food in the city.\nNow EVERYONE wants to try it.",
            captions = new[] { "\"The best food in the city\"... that's us!", "Show them the review is true." },
            firstServe = "They agree with the review!", hurry = "Everyone is waiting, hurry!",
        },
        new LevelDef
        {
            number = 33, name = "Opening a Second Branch", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "SANDWICH", "COFFEE", "FRIES" },
            time = 220f, patience = 45f, maxOrders = 3, nextOrderDelay = 3.1f,
            stars = new[] { 250, 360, 470 },
            rushHour = true, hurryGuests = true,
            cardLabel = "LEVEL 33", cardTitle = "Second Branch",
            cardText = "Nina is opening a second restaurant!\nToday she cooks the opening menu\nto show the new team.",
            captions = new[] { "A second Nina's... Grandma would be so proud.", "Every dish, every drink." },
            firstServe = "The new team is impressed!", hurry = "The opening is soon, hurry!",
        },
        new LevelDef
        {
            number = 34, name = "One Year Anniversary", scene = "level3",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "CHEESE SALAD", "SANDWICH", "FRIES", "COFFEE", "MATCHA LATTE" },
            time = 240f, patience = 45f, maxOrders = 3, nextOrderDelay = 3f,
            stars = new[] { 270, 390, 510 },
            rushHour = true, hurryGuests = true,
            cardLabel = "CHAPTER 3 FINAL", cardTitle = "One Year of Nina's",
            cardText = "One year ago, Nina opened this place.\nThe family, Grandma, and all the regulars\nare here to celebrate. The biggest night of all!",
            captions = new[] { "One year... thank you, everyone.", "Everything you learned, all at once!" },
            firstServe = "Grandma is crying happy tears!", missed = "Not tonight! Focus!", hurry = "Final rush! Make it count!",
        },
    };

    // ===== مراحل الأونلاين: مطابخ طايرة بالفضاء =====
    // رقم مرحلة الأونلاين الحالية (-1 = مو أونلاين)
    public static int Online = -1;
    // المرحلة اللي اختارتها صاحبة الغرفة بغرفة الانتظار
    public static int OnlinePick;

    public static readonly LevelDef[] OnlineLevels =
    {
        new LevelDef
        {
            number = 1, name = "Orbit Kitchen", scene = "sky1",
            recipes = new[] { "BURGER", "SALAD", "FRIES", "COFFEE" },
            time = 200f, patience = 80f, maxOrders = 3, nextOrderDelay = 5f,
            stars = new[] { 100, 170, 240 },
            cardLabel = "ONLINE 1", cardTitle = "Orbit Kitchen",
            cardText = "Nina's kitchen is floating in space!\nCook together with your friends,\nand don't fall into the stars!",
            captions = new[] { "We're cooking in space!", "Tip: Split the work. One chops, one cooks!" },
            firstServe = "Teamwork!", hurry = "Hurry, the guests are floating away!",
        },
        new LevelDef
        {
            number = 2, name = "Twin Moons", scene = "sky2",
            recipes = new[] { "BURGER", "CHEESEBURGER", "FRIES", "COFFEE", "CAFE LATTE" },
            time = 210f, patience = 70f, maxOrders = 3, nextOrderDelay = 4.5f,
            stars = new[] { 130, 210, 290 },
            cardLabel = "ONLINE 2", cardTitle = "Twin Moons",
            cardText = "Two little platforms float side by side.\nBurgers on one, drinks on the other.\nTalk to each other!",
            captions = new[] { "Two moons, one team.", "Cafe latte = brew coffee, then add milk!" },
            firstServe = "Nice pass!", hurry = "The moons are drifting, hurry!",
        },
        new LevelDef
        {
            number = 3, name = "Light Bridge", scene = "sky3",
            recipes = new[] { "SALAD", "CHEESE SALAD", "SANDWICH", "MATCHA LATTE" },
            time = 210f, patience = 65f, maxOrders = 3, nextOrderDelay = 4.2f,
            stars = new[] { 140, 220, 300 },
            cardLabel = "ONLINE 3", cardTitle = "Light Bridge",
            cardText = "Two platforms, and the only way between them\nis a bridge made of light! Food on top,\ndrinks and serving on the bottom.",
            captions = new[] { "Look, a light bridge!", "Matcha = hot water, whisk, then milk." },
            firstServe = "Out of this world!", hurry = "The bridge is flickering, hurry!",
        },
        new LevelDef
        {
            number = 4, name = "Asteroid Belt", scene = "sky4",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "FRIES", "COFFEE" },
            time = 220f, patience = 60f, maxOrders = 3, nextOrderDelay = 4f,
            stars = new[] { 160, 250, 340 },
            rushHour = true,
            cardLabel = "ONLINE 4", cardTitle = "Asteroid Belt",
            cardText = "Rocks fly all around the kitchen!\nWatch your step between the platforms!",
            captions = new[] { "Whoa, asteroids!", "Rush hour at the end, be ready!" },
            firstServe = "Smooth!", hurry = "The asteroids are coming, hurry!",
        },
        new LevelDef
        {
            number = 5, name = "Satellite Cafe", scene = "sky5",
            recipes = new[] { "SANDWICH", "COFFEE", "CAFE LATTE", "MATCHA LATTE", "FRIES" },
            time = 220f, patience = 58f, maxOrders = 3, nextOrderDelay = 3.8f,
            stars = new[] { 170, 260, 350 },
            cardLabel = "ONLINE 5", cardTitle = "Satellite Cafe",
            cardText = "Satellites fly by all day long.\nAstronauts stop for snacks and drinks!",
            captions = new[] { "What a view!", "Drinks are popular up here." },
            firstServe = "The astronauts love it!", hurry = "The satellites are leaving, hurry!",
        },
        new LevelDef
        {
            number = 6, name = "Meteor Shower", scene = "sky6",
            recipes = new[] { "BURGER", "CHEESEBURGER", "CHEESE SALAD", "FRIES", "COFFEE", "CAFE LATTE" },
            time = 230f, patience = 52f, maxOrders = 4, nextOrderDelay = 3.5f,
            stars = new[] { 190, 290, 390 },
            hurryGuests = true,
            cardLabel = "ONLINE 6", cardTitle = "Meteor Shower",
            cardText = "Meteors are falling everywhere!\nGuests want to eat fast and go home.\nStay calm and cook!",
            captions = new[] { "Was that a meteor?!", "Guests are in a hurry today." },
            firstServe = "Warm food in a meteor shower!", missed = "The meteors scared them away...", hurry = "More meteors! Hurry!",
        },
        new LevelDef
        {
            number = 7, name = "Star Kitchen", scene = "sky7",
            recipes = new[] { "BURGER", "CHEESEBURGER", "SALAD", "CHEESE SALAD", "SANDWICH", "FRIES", "COFFEE", "CAFE LATTE", "MATCHA LATTE" },
            time = 240f, patience = 50f, maxOrders = 4, nextOrderDelay = 3.2f,
            stars = new[] { 230, 340, 450 },
            rushHour = true, hurryGuests = true,
            cardLabel = "ONLINE FINAL", cardTitle = "Star Kitchen",
            cardText = "The farthest kitchen in space,\nright next to the stars.\nEverything you learned, together!",
            captions = new[] { "We made it to the stars!", "Every dish, every drink!" },
            firstServe = "Shining like a star!", missed = "Not tonight! Focus!", hurry = "Final rush! Make it count!",
        },
    };

    // الغرض: نجوم مرحلة أونلاين محفوظة.
    public static int OnlineStars(int i) { return PlayerPrefs.GetInt("OnlineStars_" + (i + 1), 0); }

    // الغرض: هل مرحلة الأونلاين مفتوحة (اللي قبلها فيها نجمة على الأقل).
    public static bool OnlineUnlocked(int i) { return UnlockAll || i <= 0 || OnlineStars(i - 1) > 0; }

    // الغرض: يُرجَع مفتاح حفظ نجوم المرحلة.
    public static string Key(int i) { return "Stars2_L" + Levels[i].number; }

    // الغرض: تُرجَع نجوم المرحلة المحفوظة.
    public static int Stars(int i)
    {
        Migrate();
        return PlayerPrefs.GetInt(Key(i), 0);
    }

    // الغرض: يُحدَّد هل المرحلة مفتوحة.
    public static bool Unlocked(int i) { return UnlockAll || i <= 0 || Stars(i - 1) > 0; }

    // الغرض: يُحسَب مجموع النجوم.
    public static int TotalStars()
    {
        int t = 0;
        for (int i = 0; i < Levels.Length; i++) t += Stars(i);
        return t;
    }

    // الغرض: تُنقَل النجوم القديمة المحفوظة باسم المشهد إلى الأرقام الجديدة.
    static void Migrate()
    {
        if (PlayerPrefs.GetInt("Stars2_Migrated", 0) == 1) return;
        int a = PlayerPrefs.GetInt("Stars_level1", 0);
        if (a > PlayerPrefs.GetInt("Stars2_L1", 0)) PlayerPrefs.SetInt("Stars2_L1", a);
        PlayerPrefs.SetInt("Stars2_Migrated", 1);
        PlayerPrefs.Save();
    }

    // الغرض: تُحفَظ النجوم إذا كانت أعلى من السابقة.
    public static void SaveStars(int stars)
    {
        if (Online >= 0)
        {
            string ok = "OnlineStars_" + (Online + 1);
            if (stars > PlayerPrefs.GetInt(ok, 0)) { PlayerPrefs.SetInt(ok, stars); PlayerPrefs.Save(); }
            return;
        }
        if (Current < 0) return;
        string k = Key(Current);
        if (stars > PlayerPrefs.GetInt(k, 0)) { PlayerPrefs.SetInt(k, stars); PlayerPrefs.Save(); }
    }

    // الغرض: للتجربة: كل المراحل تنحل بثلاث نجوم (F11 في القائمة، بالمحرر بس).
    public static void SolveAll()
    {
        Migrate();
        for (int i = 0; i < Levels.Length; i++) PlayerPrefs.SetInt(Key(i), 3);
        PlayerPrefs.Save();
    }

    // الغرض: تُشغَّل المرحلة المطلوبة.
    public static void Play(int i)
    {
        Current = i;
        Online = -1;
        Time.timeScale = 1f;
        SceneManager.LoadScene(Levels[i].scene);
    }

    // الغرض: يُحدَّد رقم المرحلة الحالية لو فُتح المشهد مباشرة من المحرر.
    static void Resolve()
    {
        string sc = SceneManager.GetActiveScene().name;
        if (Current >= 0 && Current < Levels.Length && Levels[Current].scene == sc) return;
        Current = -1;
        for (int i = 0; i < Levels.Length; i++) if (Levels[i].scene == sc) { Current = i; return; }
    }

    // الغرض: تُطبَّق إعدادات المرحلة على مدير المرحلة.
    public static void Apply(OrderManager om)
    {
        if (Online >= 0 && Online < OnlineLevels.Length)
        {
            // مرحلة أونلاين: نفس المطبخ بس فوق الغيوم
            Current = -1;
            ApplyDef(om, OnlineLevels[Online], "ONLINE ");
            return;
        }
        Resolve();
        if (Current < 0) return;
        var d = Levels[Current];
        if (d.useSceneSettings) return;
        ApplyDef(om, d, "LEVEL ");
    }

    // الغرض: تُنقَل إعدادات مرحلة وحدة لمدير المرحلة.
    static void ApplyDef(OrderManager om, LevelDef d, string prefix)
    {
        om.levelTitle = prefix + d.number + " · " + d.name.ToUpper();
        om.mealMode = false;
        om.recipeNames = d.recipes;
        om.levelTime = d.time;
        om.patience = d.patience;
        om.maxOrders = d.maxOrders;
        om.nextOrderDelay = d.nextOrderDelay;
        om.starScores = d.stars;
        om.rushHour = d.rushHour;
        om.hurryGuests = d.hurryGuests;
        om.showChapter = d.cardTitle != null;
        om.chapterLabel = d.cardLabel;
        om.chapterTitle = d.cardTitle;
        om.chapterText = d.cardText;
        if (d.captions != null) om.introCaptions = d.captions;
        if (d.meal != null)
        {
            om.mealMode = true;
            om.fixedMeal = d.meal;
            om.mealWho = d.mealWho;
            if (d.starTimes != null) om.starTimes = d.starTimes;
            if (d.doneWho != null) { om.mealDoneWho = d.doneWho; om.mealDoneLine = d.doneLine; }
        }
        om.firstServeLine = d.firstServe;
        om.missedLine = d.missed;
        om.hurryLine = d.hurry;
    }

    // الغرض: يُرجَع هل المرحلة الحالية هي آخر مرحلة في فصلها.
    public static bool IsChapterFinal { get { return Current >= 0 && System.Array.IndexOf(ChapterLast, Levels[Current].number) >= 0; } }

    // الغرض: يُرجَع هل المرحلة الحالية هي آخر مرحلة في فصلها.
    public static bool HasNext { get { return Current >= 0 && Current + 1 < Levels.Length; } }
}
