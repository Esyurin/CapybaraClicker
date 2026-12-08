#!/usr/bin/env bash
# Stop 훅: 커밋하지 않은 변경에 Assets/01_Script 아래 4.Domain 파일이 있으면
# 컴파일과 EditMode 테스트를 돌리고, 하나라도 실패하면 종료 코드 2로 멈춰 세운다.
# jq 없이 bash·git·grep·sed만 쓴다.

set -u

# 실패할 때 stderr 끝에 붙이는 안내.
readonly GUIDE="테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."

# 훅 입력(JSON)을 읽는다.
input="$(cat)"

# 이미 Stop 훅 때문에 이어서 일하는 중이면 다시 막지 않는다(같은 실패로 계속 막히지 않게).
if printf '%s' "$input" | grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
    exit 0
fi

# 프로젝트 폴더로 옮긴다. 훅에서는 CLAUDE_PROJECT_DIR, 직접 실행할 때는 git 최상위를 쓴다.
project_dir="${CLAUDE_PROJECT_DIR:-$(git rev-parse --show-toplevel 2>/dev/null)}"
cd "$project_dir" || exit 0

# 커밋하지 않은 변경(스테이징·작업 트리·새 파일) 중 4.Domain 폴더의 파일이 없으면 끝낸다.
if ! git -c core.quotePath=false status --porcelain --untracked-files=all -- Assets/01_Script 2>/dev/null \
    | grep -q '/4\.Domain/'; then
    exit 0
fi

# 1. 컴파일한다. 실패하면 오류를 적고 멈춘다.
compile_output="$(unity recompile --project-path "$project_dir" --json --no-banner --non-interactive 2>&1)"
compile_exit=$?
if [ "$compile_exit" -ne 0 ] \
    || printf '%s' "$compile_output" | grep -Eq '"(failed|compilationFailed)"[[:space:]]*:[[:space:]]*true'; then
    {
        echo "4.Domain 변경 확인: 컴파일에 실패했다."
        printf '%s\n' "$compile_output"
        echo "$GUIDE"
    } >&2
    exit 2
fi

# 2. EditMode 테스트를 돌린다. --json이면 테스트마다 한 줄씩 JSON이 나온다.
test_output="$(unity command test run --mode editor --project-path "$project_dir" --json --no-banner --non-interactive 2>&1)"
test_exit=$?

# 결과 줄(fullName이 있는 줄)을 모은다.
result_lines="$(printf '%s\n' "$test_output" | grep '"fullName"' || true)"

# 결과가 한 줄도 없으면 테스트를 돌리지 못한 것이다.
if [ -z "$result_lines" ]; then
    {
        echo "4.Domain 변경 확인: EditMode 테스트를 돌리지 못했다(종료 코드 $test_exit). Unity Editor가 켜져 연결돼 있는지 확인한다."
        printf '%s\n' "$test_output"
        echo "$GUIDE"
    } >&2
    exit 2
fi

# 실패한 테스트 줄을 고른다.
failed_lines="$(printf '%s\n' "$result_lines" | grep -E '"status"[[:space:]]*:[[:space:]]*"Failed"' || true)"

# 모두 통과했으면 끝낸다.
if [ -z "$failed_lines" ]; then
    exit 0
fi

# 실패한 테스트마다 이름과 메시지를 적고 멈춘다.
{
    echo "4.Domain 변경 확인: 실패한 EditMode 테스트가 있다."
    printf '%s\n' "$failed_lines" | while IFS= read -r line; do
        name="$(printf '%s' "$line" | sed -E 's/.*"fullName"[[:space:]]*:[[:space:]]*"(([^"\\]|\\.)*)".*/\1/')"
        message="$(printf '%s' "$line" | sed -E -n 's/.*"message"[[:space:]]*:[[:space:]]*"(([^"\\]|\\.)*)".*/\1/p')"
        # JSON 안의 줄바꿈 표시(\n)를 실제 줄바꿈으로, \"를 "로 바꿔 읽기 쉽게 한다.
        message="$(printf '%s' "$message" | sed -e 's/\\r//g' -e 's/\\n/\n    /g' -e 's/\\"/"/g')"
        echo "- $name"
        echo "    ${message:-(메시지 없음)}"
    done
    echo "$GUIDE"
} >&2
exit 2
