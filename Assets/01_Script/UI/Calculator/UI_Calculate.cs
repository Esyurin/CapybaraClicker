using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Calculate : MonoBehaviour
{
    private const string Add = "add";
    private const string Sub = "sub";
    private const string Mul = "mul";
    private const string Div = "div";

    [SerializeField] private TMP_InputField _number1;
    [SerializeField] private TMP_InputField _number2;

    [SerializeField] private Button _addButton;
    [SerializeField] private Button _subButton;
    [SerializeField] private Button _mulButton;
    [SerializeField] private Button _divButton;

    [SerializeField] private TextMeshProUGUI _result;

    [SerializeField] private CalcRequestPractice _practice;

    private void Start()
    {
        _addButton.onClick.AddListener(AddButtonOnClick);
        _subButton.onClick.AddListener(SubButtonOnClick);
        _mulButton.onClick.AddListener(MulButtonOnClick);
        _divButton.onClick.AddListener(DivButtonOnClick);
    }

    private void OnDestroy()
    {
        _addButton.onClick.RemoveListener(AddButtonOnClick);
        _subButton.onClick.RemoveListener(SubButtonOnClick);
        _mulButton.onClick.RemoveListener(MulButtonOnClick);
        _divButton.onClick.RemoveListener(DivButtonOnClick);
    }

    private void AddButtonOnClick()
    {
        int number1 = int.Parse(_number1.text);
        int number2 = int.Parse(_number2.text);
        StartCoroutine(_practice.Calculate(number1, number2, Add, result => { _result.text = $"{result}"; }));
    }

    private void SubButtonOnClick()
    {
        int number1 = int.Parse(_number1.text);
        int number2 = int.Parse(_number2.text);
        StartCoroutine(_practice.Calculate(number1, number2, Sub, result => { _result.text = $"{result}"; }));
    }

    private void MulButtonOnClick()
    {
        int number1 = int.Parse(_number1.text);
        int number2 = int.Parse(_number2.text);
        StartCoroutine(_practice.Calculate(number1, number2, Mul, result => { _result.text = $"{result}"; }));
    }

    private void DivButtonOnClick()
    {
        int number1 = int.Parse(_number1.text);
        int number2 = int.Parse(_number2.text);
        StartCoroutine(_practice.Calculate(number1, number2, Div, result => { _result.text = $"{result}"; }));
    }
}
