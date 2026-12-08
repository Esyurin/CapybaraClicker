// 값이 규칙을 지키는지 답하고, 틀렸을 때 보여 줄 안내문을 가지는 명세의 약속.
public interface ISpecification<in T>
{
    // 틀렸을 때 보여 줄 안내문.
    string ErrorMessage { get; }

    // 규칙을 지키면 true, 아니면 false. 예외를 던지지 않는다.
    bool IsSatisfiedBy(T candidate);
}
