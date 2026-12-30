# Verificação do porte para Unity — 29/12/2026

- Compilação de todos os scripts de jogo com Roslyn e referências do Unity 6000.7.1f1 concluída sem erros nem avisos. Inspeção estática da DLL temporária confirmou referências a Input System, física, IMGUI, áudio, animação e JSON.
- 121 testes da versão web passaram em 12 arquivos. Eles cobrem a referência original.
- 146 verificações em C# passaram com `dotnet run --project PortTests/PortTests.csproj -c Release`. A simulação usa piso plano, dano determinístico e substitutos para as interfaces de Unity. Exercita o Combatant, as regras, dados de animação e progressão. Não testa o renderizador, a IA da partida, GUI, controle físico ou áudio.
- 305 comparações de dados passaram com `node "My project (5)/PortTests/compare.cjs"` na pasta jogo versao inicial. Verifica tabelas de golpes, encadeamentos, tempos, quadros-chave, referências da cena e nomes de ossos nos GLBs.
- Regressões corrigidas durante os testes incluem perda de pulso do feixe curto por erro acumulado, contador de contra-ataque negativo e ausência de reembolso de energia na esquiva.

## Conferência pendente no editor

1. Abrir Assets/versa 1.unity, iniciar treino e testar os combos terrestre e aéreo com os dois personagens.
2. Conferir orientação, pés, movimento dos membros, câmera e colisão nas bordas e nos arcos da Arena 1.
3. Testar defesa, aparo, rajada, choque de feixes e transformação. Conferir pausa e retorno ao menu.
4. Verificar os inimigos nas ondas 3 e 4, som, efeitos, controle e persistência dos dois perfis após reiniciar.
5. Medir FPS em gameplay. Nenhuma taxa de quadros foi medida neste porte.

A compilação de scripts não equivale a uma build do jogador. Não foi gerado executável. O Play não foi executado neste trabalho.
