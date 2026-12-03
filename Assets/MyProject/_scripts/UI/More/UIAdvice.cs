
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIAdvice : MonoBehaviour
{
    [Header("Aviso")]
    public CanvasGroup[] avisoCanvasGroup;

    [Header("Tempos da animação")]
    public float tempoAparecer = 0.2f;
    public float tempoVisivel = 1.5f;
    public float tempoDesaparecer = 1f;

    private Coroutine animacaoAtual;

    void Start()
    {
        MostrarNull();
    }

    public void MostrarAviso()
    {
        if (avisoCanvasGroup == null)
            return; Debug.Log("Vem");

        if (animacaoAtual != null)
            StopCoroutine(animacaoAtual);

        ClearButtonSelection();
        animacaoAtual = StartCoroutine(AnimarAviso());
    }

    private void MostrarNull() 
    {
        foreach (var item in avisoCanvasGroup)
        {
            if (item != null) 
            { 
                item.alpha = 0f;
                item.interactable = false;
                item.blocksRaycasts = false;
            }

        }
    }

    private void ItemCanvasGroup(float n)
    {
        foreach (var item in avisoCanvasGroup) 
        {
            if (item != null)
                item.alpha = n; 
        }
    }

    private void ClearButtonSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private IEnumerator AnimarAviso()
    {
        // Começa invisível
        ItemCanvasGroup(0f);

        // Aparece rapidamente
        yield return StartCoroutine(
            AlterarTransparencia(0f, 1f, tempoAparecer)
        );

        // Fica visível
        yield return new WaitForSeconds(tempoVisivel);

        // Desaparece devagar
        yield return StartCoroutine(
            AlterarTransparencia(1f, 0f, tempoDesaparecer)
        );

        animacaoAtual = null;
    }

    private IEnumerator AlterarTransparencia(
        float inicio,
        float fim,
        float duracao)
    {
        float tempo = 0f;

        if (duracao <= 0f)
        {

            ItemCanvasGroup(fim);
            yield break;
        }

        while (tempo < duracao)
        {
            tempo += Time.deltaTime;

            float progresso = Mathf.Clamp01(tempo / duracao);

            var log = Mathf.Lerp(inicio, fim, progresso);
            ItemCanvasGroup(log);

            yield return null;
        }

        ItemCanvasGroup(fim);
    }
}
