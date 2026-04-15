import io.gatling.core.Predef._
import io.gatling.http.Predef._
import scala.concurrent.duration._
import java.util.UUID // Import necessário para gerar IDs únicos
import scala.util.Random

class RinhaSimulation extends Simulation {

  val httpProtocol = http
  .baseUrl("http://172.30.128.1:9999") // MUDOU PARA 9999 (Porta do Nginx/Rinha)
  .header("Connection", "keep-alive")
  .acceptHeader("application/json")
  .shareConnections

  // --- FEEDER: Gerador de dados aleatórios ---
  val feeder = Iterator.continually(Map(
    "id" -> UUID.randomUUID().toString(), // Gera um GUID/UUID novo para cada request
    "valor" -> (Random.nextInt(10000) + 100) // Valores entre 100 e 10100
  ))

  val scn = scenario("Rinha de Pagamentos")
    .feed(feeder) // CRUCIAL: Alimenta o cenário com os dados do feeder
    .exec(http("Post Payment")
      .post("/payments")
      // Aqui o Gatling vai substituir ${id} e ${valor} pelos dados do feeder
      .body(StringBody("""{"correlationId": "${id}", "amount": ${valor}}""")).asJson
      .check(status.in(200, 409))
    )
    .pause(1)
    .exec(http("Get Summary")
      .get("/payments-summary")
      .check(status.is(200))
    )

  setUp(
    scn.inject(
      rampUsersPerSec(1) to (300) during (30.seconds), // Limite de 300 usuários/sec
      constantUsersPerSec(300) during (2.minutes)
    )
  ).protocols(httpProtocol)
}