namespace Tidebar.Core;

public sealed record Kelime(string Ingilizce, string Turkce, string Ornek);

/// <summary>Günün beş İngilizce kelimesi. Liste uygulamanın içindedir, internete çıkmaz.</summary>
public static class Kelimeler
{
    public static IReadOnlyList<Kelime> Gunun(DateOnly gun, int adet = 5) =>
        [.. Enumerable.Range(0, adet).Select(i => Hepsi[(int)(((long)gun.DayNumber * adet + i) * 37 % Hepsi.Count)])];

    public static readonly IReadOnlyList<Kelime> Hepsi =
    [
        new("achieve", "başarmak", "She achieved her goal."), new("approach", "yaklaşım", "Try a different approach."), new("available", "müsait, mevcut", "The room is available."),
        new("avoid", "kaçınmak", "Avoid using your phone at night."), new("aware", "farkında", "I was not aware of it."), new("behavior", "davranış", "His behavior changed."),
        new("benefit", "yarar", "Sleep has many benefits."), new("borrow", "ödünç almak", "Can I borrow your pen?"), new("brief", "kısa", "Give me a brief answer."),
        new("capable", "yetenekli, yapabilir", "You are capable of this."), new("challenge", "zorluk, meydan okuma", "It was a real challenge."), new("claim", "iddia etmek", "He claims he saw it."),
        new("common", "yaygın, ortak", "This is a common mistake."), new("complain", "şikâyet etmek", "Nobody complained."), new("confident", "kendinden emin", "Be confident."),
        new("consider", "değerlendirmek", "Consider the cost."), new("convince", "ikna etmek", "She convinced me."), new("curious", "meraklı", "Cats are curious."),
        new("deadline", "son teslim tarihi", "The deadline is Friday."), new("decrease", "azalmak", "Prices decreased."), new("delay", "gecikme", "Sorry for the delay."),
        new("describe", "tarif etmek", "Describe the picture."), new("deserve", "hak etmek", "You deserve a break."), new("develop", "geliştirmek", "They develop games."),
        new("efficient", "verimli", "Find an efficient way."), new("encourage", "cesaretlendirmek", "My teacher encouraged me."), new("ensure", "sağlamak, garantilemek", "Ensure the door is closed."),
        new("especially", "özellikle", "I like fruit, especially apples."), new("eventually", "sonunda", "Eventually, it worked."), new("evidence", "kanıt", "There is no evidence."),
        new("expand", "genişletmek", "The city is expanding."), new("experience", "deneyim", "It was a great experience."), new("explain", "açıklamak", "Please explain it again."),
        new("familiar", "tanıdık", "His face looks familiar."), new("frequent", "sık", "Take frequent breaks."), new("gather", "toplamak", "We gathered information."),
        new("grateful", "minnettar", "I am grateful for your help."), new("guess", "tahmin etmek", "Guess the answer."), new("habit", "alışkanlık", "Reading is a good habit."),
        new("hesitate", "tereddüt etmek", "Do not hesitate to ask."), new("improve", "geliştirmek, iyileştirmek", "Practice improves your skills."), new("include", "içermek", "The price includes breakfast."),
        new("increase", "artırmak", "They increased the speed."), new("instead", "onun yerine", "Drink water instead."), new("intend", "niyet etmek", "I did not intend that."),
        new("journey", "yolculuk", "It was a long journey."), new("knowledge", "bilgi", "Knowledge is power."), new("lack", "eksiklik", "There is a lack of time."),
        new("maintain", "sürdürmek, bakımını yapmak", "Maintain a steady pace."), new("measure", "ölçmek", "Measure the distance."), new("mention", "bahsetmek", "He did not mention it."),
        new("necessary", "gerekli", "Is it necessary?"), new("notice", "fark etmek", "Did you notice the change?"), new("obvious", "açık, belli", "The answer is obvious."),
        new("occur", "meydana gelmek", "The error occurred twice."), new("opportunity", "fırsat", "Do not miss this opportunity."), new("patient", "sabırlı", "Be patient."),
        new("persuade", "ikna etmek", "I persuaded him to stay."), new("prevent", "önlemek", "It prevents accidents."), new("previous", "önceki", "See the previous page."),
        new("purpose", "amaç", "What is the purpose of this?"), new("realize", "farkına varmak", "I realized my mistake."), new("recent", "son zamanlardaki", "This is a recent photo."),
        new("recommend", "tavsiye etmek", "I recommend this book."), new("reduce", "azaltmak", "Reduce the noise."), new("reliable", "güvenilir", "She is a reliable friend."),
        new("require", "gerektirmek", "This requires patience."), new("responsible", "sorumlu", "Who is responsible?"), new("reveal", "ortaya çıkarmak", "The test revealed a bug."),
        new("several", "birkaç", "I called several times."), new("significant", "önemli", "A significant change."), new("similar", "benzer", "They look similar."),
        new("solve", "çözmek", "Solve the problem."), new("struggle", "zorlanmak", "He struggled with math."), new("suggest", "önermek", "I suggest a short walk."),
        new("sufficient", "yeterli", "We have sufficient food."), new("support", "desteklemek", "They support each other."), new("survive", "hayatta kalmak", "The plant survived."),
        new("tend", "eğiliminde olmak", "I tend to forget names."), new("thorough", "ayrıntılı", "Do a thorough check."), new("tough", "zor, sert", "It was a tough exam."),
        new("treat", "davranmak, tedavi etmek", "Treat people kindly."), new("unless", "-medikçe", "Do not call unless it is urgent."), new("useful", "faydalı", "That was useful."),
        new("various", "çeşitli", "There are various reasons."), new("wander", "dolaşmak", "We wandered around the city."), new("warn", "uyarmak", "I warned you."),
        new("whether", "-ip -mediği", "I wonder whether it works."), new("worth", "değer", "It is worth trying."), new("yet", "henüz", "I have not finished yet."),
    ];
}
