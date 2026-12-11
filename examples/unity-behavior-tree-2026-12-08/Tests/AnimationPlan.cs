using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

// 세 트리를 본문 입력으로 실행한 기록(Program.Trace)을 그린다. 기록은 Program에서 본문 표와 대조한 뒤 넘어온다.
public static class AnimationPlan
{
    private const string Idle = "#283C5E", Active = "#B0781D", Yes = "#285D59", No = "#7A3B3B", Line = "#4A5C7A", Row = "#1F2A3D";

    public static void Write(string path, string[] first, string[] running, string[] mixed)
    {
        string[] captions =
        {
            "적이 안 보여 공격은 실패, 순찰의 이동을 시작",
            "이동을 이어서 실행",
            "이동이 끝나 둘러보기 시작",
            "적 발견: 섞어 쓴 트리는 둘러보기를 끊고 조준. 모두 이어서는 계속 둘러봄",
            "조준이 끝나 사격 시작. 모두 이어서는 이제야 순찰을 끝냄",
            "섞어 쓴 트리는 사격을 이어 감. 모두 처음부터는 조준으로 되돌아감",
            "적이 사라짐: 사격을 끊고 순찰로. 모두 이어서는 안 보이는 적에게 사격 시작",
            "이동을 이어서 실행. 모두 이어서는 아직 사격 중",
            "이동이 끝나 둘러보기 시작",
            "둘러보기를 이어 감. 모두 처음부터는 다시 이동으로 되돌아감",
            "둘러보기까지 마치고 순찰 성공. 모두 처음부터는 아직 이동 중",
        };
        Program.Check(captions.Length == 11 && first.Length == 11 && running.Length == 11 && mixed.Length == 11, "장면 수");

        var steps = new List<object>();
        for (int i = 0; i < 11; i++)
        {
            bool visible = Program.VisibleAt(i + 1);
            string now = mixed[i];
            bool attack = now == "조준" || now == "사격", patrol = now == "이동" || now == "둘러보기";
            string Color(string name) => now == name ? Active : Idle;
            var nodes = new List<object>
            {
                Box("tick", $"{i + 1}틱  적 {(visible ? "보임" : "안 보임")}", -4.35f, 1.9f, 3.2f, 0.6f, visible ? Yes : No),
                Box("root", "Selector  처음부터", 0.4f, 1.9f, 3.7f, 0.6f, attack || patrol ? Active : Idle),
                Box("attack", "공격  처음부터", -2.9f, 1.0f, 3.0f, 0.6f, attack ? Active : Idle),
                Box("patrol", "순찰  이어서", 3.7f, 1.0f, 2.7f, 0.6f, patrol ? Active : Idle),
                Box("see", "적 보임?", -4.9f, 0.1f, 1.9f, 0.6f, visible ? Yes : No),
                Box("shoot", "조준 후 사격  이어서", -1.4f, 0.1f, 4.0f, 0.6f, attack ? Active : Idle),
                Box("move", "이동", 2.5f, 0.1f, 1.5f, 0.6f, Color("이동")),
                Box("look", "둘러보기", 4.8f, 0.1f, 2.1f, 0.6f, Color("둘러보기")),
                Box("aim", "조준", -2.4f, -0.75f, 1.5f, 0.55f, Color("조준")),
                Box("fire", "사격", -0.4f, -0.75f, 1.5f, 0.55f, Color("사격")),
                Box("rowFirst", $"모두 처음부터:  {first[i]}", -3.05f, -1.8f, 5.5f, 0.65f, Row),
                Box("rowRunning", $"모두 이어서:  {running[i]}", 3.05f, -1.8f, 5.5f, 0.65f, Row),
            };
            // 부모 아래 세로선, 가로선, 자식 위 세로선
            Link(nodes, "r", 0.4f, 1.9f, 1.0f, -2.9f, 3.7f);
            Link(nodes, "a", -2.9f, 1.0f, 0.1f, -4.9f, -1.4f);
            Link(nodes, "p", 3.7f, 1.0f, 0.1f, 2.5f, 4.8f);
            Link(nodes, "s", -1.4f, 0.1f, -0.75f, -2.4f, -0.4f);
            Console.WriteLine($"TRACE: {i + 1} visible={visible} first={first[i]} running={running[i]} mixed={now}");
            steps.Add(new { caption = captions[i], nodes });
        }
        var plan = new { title = "행동 트리: 어디서부터 다시 실행할까", fps = 10, framesPerStep = 24, steps };
        File.WriteAllText(path, JsonSerializer.Serialize(plan, new JsonSerializerOptions {
            WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    private static object Box(string id, string label, float x, float y, float width, float height, string color) =>
        new { id, label, x, y, width, height, color };

    private static void Link(List<object> nodes, string id, float parentX, float parentY, float childY, float left, float right)
    {
        float middle = (parentY + childY) / 2f, half = (parentY - childY) / 2f;
        nodes.Add(Box(id + "0", "", parentX, parentY - half / 2f, 0.04f, half, Line));
        nodes.Add(Box(id + "1", "", (left + right) / 2f, middle, right - left, 0.04f, Line));
        nodes.Add(Box(id + "2", "", left, childY + half / 2f, 0.04f, half, Line));
        nodes.Add(Box(id + "3", "", right, childY + half / 2f, 0.04f, half, Line));
    }
}
