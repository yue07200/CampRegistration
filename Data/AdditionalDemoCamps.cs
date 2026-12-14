using CampRegistration.Models;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Data;

public static class AdditionalDemoCamps
{
    public static async Task AddAsync(CampDbContext db)
    {
        var examples = new[]
        {
            (Name: "AI 人工智慧體驗營", Location: "資訊大樓 302 電腦教室", Description: "認識生成式 AI 與機器學習的基本概念，透過生活案例與小組實作，完成簡單的 AI 應用創作。", Days: 28, Capacity: 30),
            (Name: "創意數位攝影營", Location: "藝文中心 多媒體教室", Description: "學習影像構圖、光線運用與手機攝影技巧，實際走訪校園拍攝並分享個人作品。", Days: 35, Capacity: 24),
            (Name: "桌遊策略與團隊合作營", Location: "學生活動中心 交誼廳", Description: "透過策略桌遊與小組挑戰，培養溝通、邏輯推理與團隊協作能力，適合首次參與營隊的同學。", Days: 42, Capacity: 32),
            (Name: "永續環境探索營", Location: "校園生態步道與自然教室", Description: "從校園生態觀察與資源循環出發，認識永續生活，並設計可在日常生活中實踐的環保行動。", Days: 49, Capacity: 25)
        };
        var existing = await db.Camps.Select(c => c.Name).ToListAsync();
        foreach (var example in examples)
        {
            if (existing.Contains(example.Name)) continue;
            var date = DateTime.Today.AddDays(example.Days).AddHours(9);
            var camp = new Camp { Name = example.Name, Location = example.Location, Description = example.Description };
            camp.Sessions.Add(new CampSession
            {
                ActivityDate = date, RegistrationStart = DateTime.Today.AddDays(-1),
                RegistrationEnd = date.AddDays(-5), Capacity = example.Capacity
            });
            db.Camps.Add(camp);
        }
        await db.SaveChangesAsync();
    }
}
