using UnityEngine;

/// <summary>
/// LeanTween 容量兜底。
/// 抖音小游戏（WebGL）构建里 LeanTween 的静态字段初始值可能丢失（maxTweens 变成 0），
/// 于是每次调用都打印 "You have run out of available spaces for tweening"，并伴随
/// "ArgumentException: Delegate to an instance method cannot have null 'this'"，
/// UI 的补间动画、按钮点击反馈全部失效。
/// 这里在任何场景加载之前强制按 600 个补间槽位初始化，避免容量为 0。
/// 已有初始化时 LeanTween.init 内部会自己跳过（tweens 非 null 时直接 return），不会重复分配。
/// </summary>
public static class LeanTweenBootstrap
{
    private const int MaxTweens = 600;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        LeanTween.init(MaxTweens);
    }
}
