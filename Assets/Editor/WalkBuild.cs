using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

internal static class WalkBuild
{
    public static void Windows()
    {
        foreach(string file in new[]{"home","paths","grove","illumination","ridge","design","contours"})
            if(!File.Exists("Assets/StreamingAssets/"+file+".yt"))throw new BuildFailedException("缺少场景资源 "+file);
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/Home.unity"},
            target=BuildTarget.StandaloneWindows64, locationPathName="Player/Yunting.exe",
            options=BuildOptions.CompressWithLz4
        });
        if(r.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Build failed "+r.summary.result);
        Debug.Log("Walk build OK "+r.summary.totalSize);
    }
}
