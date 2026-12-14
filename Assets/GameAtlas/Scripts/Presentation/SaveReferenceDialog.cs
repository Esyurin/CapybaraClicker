using System.Collections.Generic;
using System.Linq;
using GameAtlas.Features.Workspace;
using GameAtlas.Models;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 게임·이미지 레퍼런스를 고른 프로젝트·컬렉션에 저장하는 대화상자
    public sealed class SaveReferenceDialog
    {
        private readonly GameAtlasUI _ui;
        private readonly WorkspaceService _workspace;
        private readonly VisualElement _backdrop;
        private readonly Label _target;
        private readonly TextField _newProject;
        private readonly DropdownField _project;
        private readonly DropdownField _collection;
        private readonly TextField _memo;
        private readonly TextField _tags;
        private readonly Label _message;
        private readonly Button _confirm;

        private Reference _draft;
        private string _lastProjectId;
        private string _lastCollectionId;

        public SaveReferenceDialog(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;
            _workspace = ui.Services.Workspace;

            // 요소를 찾고 버튼을 연결한다
            _backdrop = root.Q("save-dialog");
            _target = root.Q<Label>("save-target");
            _newProject = root.Q<TextField>("save-new-project");
            _project = root.Q<DropdownField>("save-project");
            _collection = root.Q<DropdownField>("save-collection");
            _memo = root.Q<TextField>("save-memo");
            _tags = root.Q<TextField>("save-tags");
            _message = root.Q<Label>("save-message");
            _confirm = root.Q<Button>("save-confirm");
            _newProject.textEdition.placeholder = "새 프로젝트 이름";
            _tags.textEdition.placeholder = "쉼표로 구분 (예: UI, 전투, 컬러)";
            root.Q<Button>("save-cancel").clicked += Close;
            root.Q<Button>("save-create-project").clicked += CreateProject;
            _confirm.clicked += Confirm;
            _backdrop.RegisterCallback<ClickEvent>(evt =>
            {
                // 대화상자 바깥 어두운 영역을 누르면 닫는다
                if (evt.target == _backdrop)
                {
                    Close();
                }
            });
            _project.RegisterValueChangedCallback(_ => FillCollections(null));
        }

        public bool IsOpen => _backdrop.ClassListContains("visible");

        // 저장할 레퍼런스 초안으로 대화상자를 연다
        public void Open(Reference draft, string targetText)
        {
            // 입력칸을 비우고 대상 설명을 채운다
            _draft = draft;
            _target.text = targetText + (draft.IsMock ? "  [MOCK 데이터]" : "");
            _memo.value = "";
            _tags.value = "";
            _newProject.value = "";
            _message.text = "";

            // 마지막으로 쓴 프로젝트·컬렉션을 기본으로 고른다
            FillProjects(_lastProjectId);
            FillCollections(_lastCollectionId);
            _backdrop.AddToClassList("visible");
        }

        public void Close()
        {
            _backdrop.RemoveFromClassList("visible");
            _draft = null;
        }

        // 프로젝트를 바로 만들고 선택한다
        private void CreateProject()
        {
            string name = (_newProject.value ?? "").Trim();
            if (name.Length == 0)
            {
                _message.text = "새 프로젝트 이름을 입력하세요.";
                return;
            }

            Project project = _workspace.CreateProject(name);
            _newProject.value = "";
            _message.text = "";
            FillProjects(project.Id);
            FillCollections(null);
        }

        // 고른 컬렉션에 저장한다. 중복이면 알리고 닫지 않는다
        private void Confirm()
        {
            // 대상 프로젝트와 컬렉션을 확인한다
            Project project = SelectedProject();
            Collection collection = SelectedCollection(project);
            if (_draft == null || project == null || collection == null)
            {
                _message.text = "저장할 프로젝트와 컬렉션을 먼저 만들거나 고르세요.";
                return;
            }

            // 메모와 태그를 붙여 저장한다
            _draft.Memo = _memo.value ?? "";
            _draft.Tags = WorkspaceService.ParseTags(_tags.value);
            if (!_workspace.AddReference(project.Id, collection.Id, _draft))
            {
                _message.text = string.IsNullOrEmpty(_workspace.LastError)
                    ? "이미 이 컬렉션에 저장된 레퍼런스입니다. 다른 컬렉션을 고르세요."
                    : _workspace.LastError;
                return;
            }

            // 다음 저장에 쓸 기본값을 기억하고 닫는다
            _lastProjectId = project.Id;
            _lastCollectionId = collection.Id;
            Close();
            _ui.ShowToast($"저장했습니다 · {project.Name} / {collection.Name}");
        }

        // 프로젝트 드롭다운을 채운다
        private void FillProjects(string selectId)
        {
            IReadOnlyList<Project> projects = _workspace.Projects;
            _project.choices = projects.Select((p, i) => $"{p.Name}").ToList();
            int index = projects.ToList().FindIndex(p => p.Id == selectId);
            if (projects.Count == 0)
            {
                _project.SetValueWithoutNotify("프로젝트 없음");
                _message.text = "프로젝트가 없습니다. 위에 이름을 입력하고 \"새 프로젝트\"를 누르세요.";
            }
            else
            {
                _project.index = index >= 0 ? index : 0;
            }

            _confirm.SetEnabled(projects.Count > 0);
        }

        // 고른 프로젝트의 컬렉션 드롭다운을 채운다
        private void FillCollections(string selectId)
        {
            Project project = SelectedProject();
            List<Collection> collections = project?.Collections ?? new List<Collection>();
            _collection.choices = collections.Select(c => $"{c.Name} ({c.References.Count})").ToList();
            int index = collections.FindIndex(c => c.Id == selectId);
            if (collections.Count == 0)
            {
                _collection.SetValueWithoutNotify("컬렉션 없음");
            }
            else
            {
                _collection.index = index >= 0 ? index : 0;
            }
        }

        private Project SelectedProject()
        {
            int index = _project.index;
            return index >= 0 && index < _workspace.Projects.Count ? _workspace.Projects[index] : null;
        }

        private Collection SelectedCollection(Project project)
        {
            int index = _collection.index;
            return project != null && index >= 0 && index < project.Collections.Count ? project.Collections[index] : null;
        }
    }
}
