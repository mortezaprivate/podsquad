import pygame

from audio_engine import AudioEngine
from config import DEFAULT_EVENT_DURATIONS, FPS, SCREEN_HEIGHT, SCREEN_WIDTH

# Demo application class

class DemoApp:
    def __init__(self):
        self.audio = AudioEngine()
        self.screen = pygame.display.set_mode((SCREEN_WIDTH, SCREEN_HEIGHT))
        pygame.display.set_caption("Whale Audio Live Demo")
        self.font = pygame.font.SysFont(None, 28)
        self.clock = pygame.time.Clock()
        self.running = True

    # Print demo controls to terminal
    def print_controls(self) -> None:
        print("\n--- Live Whale Audio Demo Controls ---")
        print("1 = Healthy ocean preset")
        print("2 = Ship event")
        print("3 = Pollution / debris")
        print("4 = Pollution / splashing")
        print("5 = Pollution / bubbles")
        print("6 = Speak to baby")
        print("7 = Surfacing")
        print("SPACE = Send whale call")
        print("R = Reset healthy")
        print("Q or ESC = Quit")
        print("--------------------------------------")
        self.audio.state.print_state()

    # Handles keyboard presses and calls associated controls
    def handle_keydown(self, key: int) -> None:
        if key in (pygame.K_ESCAPE, pygame.K_q):
            self.running = False
        elif key == pygame.K_1:
            self.audio.apply_preset("healthy")
        elif key == pygame.K_2:
            self.audio.trigger_ship()
        elif key == pygame.K_3:
            self.audio.trigger_pollution("debris")
        elif key == pygame.K_4:
            self.audio.trigger_pollution("splashing")
        elif key == pygame.K_5:
            self.audio.trigger_pollution("bubbles")
        elif key == pygame.K_6:
            self.audio.trigger_speak_to_baby()
        elif key == pygame.K_7:
            self.audio.trigger_surfacing()
        elif key == pygame.K_r:
            self.audio.apply_preset("healthy")
        elif key == pygame.K_SPACE:
            self.audio.trigger_whale_call()
    
    # Draws instructions/controls and demo state to demo window
    def draw(self) -> None:
        self.screen.fill((15, 30, 50))

        lines = [
            "Whale Audio Live Demo",
            "",
            "1 Healthy | 2 Ship | 3 Debris | 4 Splashing | 5 Bubbles",
            "6 Speak to baby | 7 Surfacing | SPACE Whale call | R Reset | Q Quit",
            "",
            *self.audio.state.as_lines(),
            "",
            f"ship default duration:          {DEFAULT_EVENT_DURATIONS['ship']:.1f}s",
            f"pollution default duration:     {DEFAULT_EVENT_DURATIONS['pollution']:.1f}s",
            f"surfacing default duration:     {DEFAULT_EVENT_DURATIONS['surfacing']:.1f}s",
            f"speak-to-baby default duration: {DEFAULT_EVENT_DURATIONS['speak_to_baby']:.1f}s",
        ]

        y = 20
        for line in lines:
            text = self.font.render(line, True, (230, 240, 255))
            self.screen.blit(text, (20, y))
            y += 28
        pygame.display.flip()

    # Start and run game, and process events
    def run(self) -> None:
        self.audio.start_ambience()
        self.print_controls()

        while self.running:
            for event in pygame.event.get():
                if event.type == pygame.QUIT:
                    self.running = False
                elif event.type == pygame.KEYDOWN:
                    self.handle_keydown(event.key)
            
            self.draw()
            self.clock.tick(FPS)
        
        self.audio.stop()

# run main
if __name__ == "__main__":
    app = DemoApp()
    app.run()