using System;
using System.Collections.Generic;

namespace GameAtlas.Models
{
    // 레퍼런스가 가리키는 대상의 종류
    public enum ReferenceType
    {
        Game,
        Image
    }

    // 저장 파일 전체. 버전은 나중에 구조가 바뀔 때 옮겨 담기 위해 둔다
    [Serializable]
    public sealed class WorkspaceData
    {
        public int Version = 1;
        public List<Project> Projects = new List<Project>();
    }

    // 게임 개발 프로젝트 하나
    [Serializable]
    public sealed class Project
    {
        public string Id;
        public string Name;
        public DateTime CreatedAt;
        public List<Collection> Collections = new List<Collection>();
    }

    // 프로젝트 안의 레퍼런스 묶음
    [Serializable]
    public sealed class Collection
    {
        public string Id;
        public string Name;
        public DateTime CreatedAt;
        public List<Reference> References = new List<Reference>();
    }

    // 게임 또는 이미지 한 장을 가리키는 레퍼런스
    [Serializable]
    public sealed class Reference
    {
        public string Id;
        public ReferenceType Type;
        public long GameId;
        public string GameName;
        public string ImageId;
        public MediaKind? ImageKind;
        public string ImageUrl;
        public string SourceUrl;
        public string Memo = "";
        public List<string> Tags = new List<string>();
        public DateTime CreatedAt;
        public bool IsMock;

        // 같은 대상인지 가르는 키. 같은 컬렉션에 같은 키가 두 번 들어가지 않게 한다
        public string TargetKey => Type == ReferenceType.Game ? $"game:{GameId}" : $"image:{ImageKind}:{ImageId}";
    }
}
