using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [SerializeField] private DevilBoss boss;
    [SerializeField] private BlackKnight knightPrefab;
    [SerializeField] private Transform[] spawnPoints;          // posições no alto da arena
    [SerializeField] private int[] waveSizes = { 2, 3, 3, 4 }; // depois da última, repete a última
    [SerializeField] private float startDelay = 3f;
    [SerializeField] private float betweenWaves = 2f;
    [SerializeField] private float extraOffsetX = 1.2f;        // afastamento quando há mais cavaleiros que pontos

    private readonly List<BlackKnight> alive = new List<BlackKnight>();

    void Start() => StartCoroutine(Loop());

    private IEnumerator Loop()
    {
        yield return new WaitForSeconds(startDelay);
        int wave = 0;

        while (!boss.IsDead)
        {
            int size = waveSizes[Mathf.Min(wave, waveSizes.Length - 1)];
            alive.Clear();

            // Todos nascem no mesmo frame
            for (int i = 0; i < size; i++)
            {
                Transform p = spawnPoints[i % spawnPoints.Length];
                Vector3 offset = new Vector3((i / spawnPoints.Length) * extraOffsetX, 0f, 0f);

                BlackKnight k = Instantiate(knightPrefab, p.position + offset, Quaternion.identity);
                k.SpawnFromSky();
                alive.Add(k);
            }
            yield return null;

            // espera todos morrerem
            while (!boss.IsDead && alive.Exists(k => k != null && !k.IsDead))
                yield return null;
            if (boss.IsDead) yield break;

            // wave limpa: o Diabo levanta e anda
            boss.StartWalk();
            yield return null;
            while (boss.Walking) yield return null;

            wave++;
            yield return new WaitForSeconds(betweenWaves);
        }
    }
}