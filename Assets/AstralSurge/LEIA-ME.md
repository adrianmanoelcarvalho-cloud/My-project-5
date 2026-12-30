# GRAND FIGHTER Z · Arena 1

Abra a cena existente `Assets/versa 1.unity`. O comando antigo de criar uma cena de teste gera outro cenário e não é necessário para jogar.

No Play, Enter inicia as ondas e 2 inicia o treino. O menu alterna entre Kael e Lyra. O jogo usa perfis novos e independentes no PlayerPrefs para cada personagem. A gravação do navegador continua separada.

| Ação | Teclado e mouse | Controle |
|---|---|---|
| Movimento e câmera | WASD e mouse ou setas | Analógicos esquerdo e direito |
| Corrida e aceleração no ar | Shift esquerdo | L3 |
| Salto e subida | Espaço | Botão inferior |
| Voo | F ou salto no ar | Direcional direito |
| Descida | C ou Ctrl esquerdo | Direcional para baixo |
| Combo | Esquerdo do mouse | Botão da esquerda |
| Pesado | Direito do mouse | Botão superior |
| Defesa | X | LB |
| Esquiva | Q | Botão da direita |
| Teleporte | E | Direcional esquerdo |
| Energia | Z | LT |
| Rajada | R | RB |
| Lança Nova | Segurar G | RT |
| Transformação | T | Direcional para cima |
| Travar ou trocar alvo | Tab ou clique central, V | R3, Select |
| Pausa | Esc ou P | Start |

No chão, encadeie quatro ataques leves e finalize com um pesado. No ar, encadeie três leves. Para aparar, comece a defender nos 0,2 segundos anteriores ao impacto corpo a corpo. O contra-ataque fica disponível por 1,2 segundo no ataque leve. Em um choque de feixes, repita o comando de especial.

Os pontos de atributo e de habilidade ficam na tela Evolução. A Ascensão Astral fica disponível no nível 1 e o Surto Zênite no nível 6. O modo treino concede XP por dano. No modo de ondas, há um chefe a cada quarta onda.

## Estado da migração

O jogo usa as tabelas e os quadros-chave da versão web com uma nova implementação em C# para física, decisões dos inimigos, câmera, efeitos, som e menus. A câmera, o ritmo dos combates, as poses e as colisões ainda precisam de conferência no Play. A interface é voltada a PC. Os menus usam mouse e não oferecem navegação completa pelo controle.
