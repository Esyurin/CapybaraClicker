using System;
using System.Collections.Generic;
using System.Linq;
using GameAtlas.Infrastructure.Persistence;
using GameAtlas.Models;

namespace GameAtlas.Features.Workspace
{
    // 프로젝트·컬렉션·레퍼런스를 만들고 지우며 바뀔 때마다 JSON으로 저장하는 서비스
    public sealed class WorkspaceService
    {
        public const string DefaultCollectionName = "기본 컬렉션";
        private const string FileName = "workspace.json";
        private const int MaxNameLength = 60;

        private readonly JsonFileStore _store;
        private WorkspaceData _data = new WorkspaceData();

        public WorkspaceService(JsonFileStore store)
        {
            _store = store;
        }

        public IReadOnlyList<Project> Projects => _data.Projects;
        public string LastError { get; private set; }

        public event Action Changed;

        // 저장 파일을 읽는다. 없거나 깨졌으면 빈 작업 공간으로 시작한다
        public void Load()
        {
            // 읽기 실패 문장을 남겨 화면에서 알린다
            if (_store.TryLoad(FileName, out WorkspaceData loaded, out string error))
            {
                _data = loaded;
            }
            else
            {
                _data = new WorkspaceData();
            }

            _data.Projects ??= new List<Project>();
            LastError = error;
            Changed?.Invoke();
        }

        // 프로젝트를 만들고 기본 컬렉션을 하나 넣는다
        public Project CreateProject(string name)
        {
            // 이름을 다듬고 프로젝트를 만든다
            Project project = new Project { Id = NewId(), Name = CleanName(name, "새 프로젝트"), CreatedAt = DateTime.UtcNow };
            project.Collections.Add(NewCollection(DefaultCollectionName));
            _data.Projects.Add(project);
            Save();
            return project;
        }

        // 프로젝트를 지운다
        public void DeleteProject(string projectId)
        {
            _data.Projects.RemoveAll(p => p.Id == projectId);
            Save();
        }

        // 프로젝트 이름을 바꾼다
        public void RenameProject(string projectId, string name)
        {
            Project project = FindProject(projectId);
            if (project == null)
            {
                return;
            }

            project.Name = CleanName(name, project.Name);
            Save();
        }

        // 프로젝트 안에 컬렉션을 만든다
        public Collection CreateCollection(string projectId, string name)
        {
            Project project = FindProject(projectId);
            if (project == null)
            {
                return null;
            }

            Collection collection = NewCollection(CleanName(name, "새 컬렉션"));
            project.Collections.Add(collection);
            Save();
            return collection;
        }

        // 컬렉션을 지운다
        public void DeleteCollection(string projectId, string collectionId)
        {
            FindProject(projectId)?.Collections.RemoveAll(c => c.Id == collectionId);
            Save();
        }

        // 레퍼런스를 컬렉션에 넣는다. 같은 대상이 이미 있으면 넣지 않고 false를 돌려준다
        public bool AddReference(string projectId, string collectionId, Reference reference)
        {
            // 대상 컬렉션을 찾는다
            Collection collection = FindCollection(projectId, collectionId);
            if (collection == null)
            {
                return false;
            }

            // 같은 컬렉션에 같은 대상이 있으면 막는다
            if (collection.References.Any(r => r.TargetKey == reference.TargetKey))
            {
                return false;
            }

            // 식별자와 생성일을 채워 저장한다
            reference.Id = NewId();
            reference.CreatedAt = DateTime.UtcNow;
            reference.Tags = NormalizeTags(reference.Tags);
            collection.References.Insert(0, reference);
            Save();
            return true;
        }

        // 레퍼런스를 지운다
        public void DeleteReference(string projectId, string collectionId, string referenceId)
        {
            FindCollection(projectId, collectionId)?.References.RemoveAll(r => r.Id == referenceId);
            Save();
        }

        // 레퍼런스의 메모와 태그를 바꾼다
        public void UpdateReferenceNotes(string projectId, string collectionId, string referenceId, string memo, IEnumerable<string> tags)
        {
            Reference reference = FindCollection(projectId, collectionId)?.References.FirstOrDefault(r => r.Id == referenceId);
            if (reference == null)
            {
                return;
            }

            reference.Memo = memo ?? "";
            reference.Tags = NormalizeTags(tags);
            Save();
        }

        // ID로 프로젝트를 찾는다
        public Project FindProject(string projectId)
        {
            return _data.Projects.FirstOrDefault(p => p.Id == projectId);
        }

        // ID로 컬렉션을 찾는다
        public Collection FindCollection(string projectId, string collectionId)
        {
            return FindProject(projectId)?.Collections.FirstOrDefault(c => c.Id == collectionId);
        }

        // "a, b, #c" 같은 입력을 태그 목록으로 나눈다
        public static List<string> ParseTags(string text)
        {
            return NormalizeTags((text ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // 태그를 다듬고 중복을 지운다
        private static List<string> NormalizeTags(IEnumerable<string> tags)
        {
            return (tags ?? Enumerable.Empty<string>())
                .Select(t => t.Trim().TrimStart('#'))
                .Where(t => t.Length > 0)
                .Select(t => t.Length > 30 ? t.Substring(0, 30) : t)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // 파일에 쓰고 화면에 바뀌었음을 알린다
        private void Save()
        {
            _store.TrySave(FileName, _data, out string error);
            LastError = error;
            Changed?.Invoke();
        }

        // 새 컬렉션 객체를 만든다
        private static Collection NewCollection(string name)
        {
            return new Collection { Id = NewId(), Name = name, CreatedAt = DateTime.UtcNow };
        }

        // 이름 앞뒤 공백을 지우고 길이를 제한한다
        private static string CleanName(string name, string fallback)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return fallback;
            }

            return trimmed.Length > MaxNameLength ? trimmed.Substring(0, MaxNameLength) : trimmed;
        }

        private static string NewId()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}
